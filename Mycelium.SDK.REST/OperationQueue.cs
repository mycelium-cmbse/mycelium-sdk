// ------------------------------------------------------------------------------------------------
//  <copyright file="OperationQueue.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.REST
{
    using System;
    using System.Reactive;
    using System.Reactive.Concurrency;
    using System.Reactive.Linq;
    using System.Reactive.Subjects;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Runs asynchronous operations in admission order on one reader, isolating individual failures.
    /// </summary>
    internal sealed class OperationQueue : IAsyncDisposable
    {
        /// <summary>
        /// Serializes producers, never the work or its continuations.
        /// </summary>
#if NET9_0_OR_GREATER
        private readonly Lock admission = new();
#else
        private readonly object admission = new();
#endif

        /// <summary>
        /// Cold operations started only by the reader.
        /// </summary>
        private readonly Subject<IObservable<Unit>> pending = new();

        /// <summary>
        /// The single subscription that drains accepted work.
        /// </summary>
        private readonly IDisposable reader;

        /// <summary>
        /// Completes once the reader has released the queue.
        /// </summary>
        private readonly TaskCompletionSource<bool> drained = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>
        /// Whether the queue has stopped accepting work.
        /// </summary>
        private bool stopped;

        /// <summary>
        /// Starts the single reader.
        /// </summary>
        public OperationQueue()
        {
            this.reader = this.pending.ObserveOn(TaskPoolScheduler.Default).Concat().Subscribe(_ => { }, this.Complete);
        }

        /// <summary>
        /// Orders a synchronous admission decision and its submissions relative to other producers.
        /// </summary>
        /// <typeparam name="T">The result of admission.</typeparam>
        /// <param name="admit">The short decision, which must not wait for the reader or invoke external callbacks.</param>
        /// <returns>The admission result, without waiting for any work it submitted.</returns>
        internal T Admit<T>(Func<T> admit)
        {
            lock (this.admission)
            {
                return admit();
            }
        }

        /// <summary>
        /// Queues work. Cancellation skips pending work and signals active work without abandoning its completion.
        /// </summary>
        /// <typeparam name="T">The operation result.</typeparam>
        /// <param name="operation">The work to run on the reader.</param>
        /// <param name="lifetime">The lifetime shared by related operations.</param>
        /// <param name="caller">The caller's cancellation token.</param>
        /// <returns>The completion of this operation only.</returns>
        /// <exception cref="ObjectDisposedException">Admission has stopped.</exception>
        public Task<T> EnqueueAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken lifetime, CancellationToken caller = default)
        {
            lock (this.admission)
            {
#if NET8_0_OR_GREATER
                ObjectDisposedException.ThrowIf(this.stopped, this);
#else
                if (this.stopped)
                {
                    throw new ObjectDisposedException(nameof(OperationQueue));
                }
#endif

                var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
                var retired = lifetime.Register(() => completion.TrySetCanceled(lifetime));
                var cancelled = caller.Register(() => completion.TrySetCanceled(caller));

                this.pending.OnNext(Observable.FromAsync(async () =>
                {
                    retired.Dispose();
                    cancelled.Dispose();

                    if (completion.Task.IsCompleted)
                    {
                        return;
                    }

                    try
                    {
                        using var linked = CancellationTokenSource.CreateLinkedTokenSource(lifetime, caller);
                        linked.Token.ThrowIfCancellationRequested();
                        completion.TrySetResult(await operation(linked.Token).ConfigureAwait(false));
                    }
                    catch (OperationCanceledException) when (caller.IsCancellationRequested || lifetime.IsCancellationRequested)
                    {
                        completion.TrySetCanceled(caller.IsCancellationRequested ? caller : lifetime);
                    }
                    catch (Exception exception)
                    {
                        completion.TrySetException(exception);
                    }
                }));

                return completion.Task;
            }
        }

        /// <summary>
        /// Stops admission and drains all previously admitted operations.
        /// </summary>
        /// <returns>The same shutdown completion for every caller.</returns>
        public ValueTask DisposeAsync()
        {
            this.Stop();
            return new ValueTask(this.drained.Task);
        }

        /// <summary>
        /// Ends admission without waiting for the active operation.
        /// </summary>
        internal void Stop()
        {
            lock (this.admission)
            {
                if (!this.stopped)
                {
                    this.stopped = true;
                    this.pending.OnCompleted();
                }
            }
        }

        /// <summary>
        /// Releases the subscription after the last operation completes.
        /// </summary>
        private void Complete()
        {
            this.reader.Dispose();
            this.pending.Dispose();
            this.drained.TrySetResult(true);
        }
    }
}
