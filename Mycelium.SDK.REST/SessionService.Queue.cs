// ------------------------------------------------------------------------------------------------
//  <copyright file="SessionService.Queue.cs" company="Starion Group S.A.">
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
    using System.Reactive.Linq;
    using System.Reactive.Subjects;
    using System.Threading;
    using System.Threading.Tasks;

    using ErrorOr;

    using Microsoft.Extensions.Logging;

    public sealed partial class SessionService
    {
        /// <summary>The single stream of cold operations admitted by this session.</summary>
        private readonly Subject<IObservable<Unit>> pendingOperations = new();

        /// <summary>Orders admission and connection retirement, never native work or subscriber delivery.</summary>
        private readonly object admission = new();

        /// <summary>Owns the single-reader processing subscription until shutdown finishes.</summary>
        private readonly IDisposable operationProcessing;

        /// <summary>Completes once the reader has drained after disposal.</summary>
        private readonly TaskCompletionSource<bool> shutdownComplete = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Identifies and cancels work admitted to the current connection, including opening.</summary>
        private CancellationTokenSource connection;

        /// <summary>The native close barrier shared by concurrent callers.</summary>
        private Task<ErrorOr<Success>> closing = Task.FromResult<ErrorOr<Success>>(Result.Success);

        /// <summary>Prevents further admission once shutdown starts.</summary>
        private volatile bool disposed;

        /// <summary>Retires the connection and finishes the queue after native cleanup.</summary>
        public void Dispose()
        {
            this.Retire(true);
        }

        /// <summary>Retires the connection and waits for native cleanup and reader shutdown.</summary>
        /// <returns>The completion of shutdown.</returns>
        public ValueTask DisposeAsync()
        {
            this.Dispose();
            return new ValueTask(this.shutdownComplete.Task);
        }

        /// <summary>Unpublishes the revision immediately and reserves the next native operation for closure.</summary>
        /// <param name="dispose">Whether to stop accepting work permanently.</param>
        /// <returns>The completion of native closure.</returns>
        private Task<ErrorOr<Success>> Retire(bool dispose)
        {
            CancellationTokenSource retired;
            Task<ErrorOr<Success>> completion;

            lock (this.admission)
            {
                if (this.disposed)
                {
                    return this.closing;
                }

                retired = this.connection;
                this.connection = null;
                var address = this.ServerAddress;
                this.PublishRevision(null);

                if (retired != null)
                {
                    this.closing = this.EnqueueAsync(_ => this.CloseCoreAsync(address), CancellationToken.None, CancellationToken.None);
                }

                completion = this.closing;

                if (dispose)
                {
                    this.disposed = true;
                    this.pendingOperations.OnCompleted();
                }
            }

            this.CancelConnection(retired);
            return completion;
        }

        /// <summary>Cancels pending admissions and active requests outside the admission lock.</summary>
        /// <param name="retired">The retired lifetime, if any.</param>
        private void CancelConnection(CancellationTokenSource retired)
        {
            if (retired == null)
            {
                return;
            }

            using (retired)
            {
                try
                {
                    retired.Cancel();
                }
                catch (AggregateException exception)
                {
                    this.logger.LogError(exception, "A session cancellation callback failed");
                }
            }
        }

        /// <summary>Admits a cold operation under the admission lock. Only the reader invokes its delegate.</summary>
        /// <typeparam name="T">The operation result.</typeparam>
        /// <param name="operation">The operation to execute.</param>
        /// <param name="lifetime">The connection token, or none for native cleanup.</param>
        /// <param name="caller">The caller's token.</param>
        /// <returns>The completion of the operation or cancellation before it starts.</returns>
        private Task<T> EnqueueAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken lifetime, CancellationToken caller)
        {
            var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            var pending = lifetime.Register(() => completion.TrySetCanceled(lifetime));

            this.pendingOperations.OnNext(Observable.FromAsync(async () =>
            {
                pending.Dispose();

                if (completion.Task.IsCompleted)
                {
                    return;
                }

                try
                {
                    using var linked = CancellationTokenSource.CreateLinkedTokenSource(lifetime, caller);

                    if (lifetime.CanBeCanceled && !this.IsCurrent(lifetime))
                    {
                        completion.TrySetCanceled(lifetime);
                        return;
                    }

                    completion.TrySetResult(await operation(linked.Token).ConfigureAwait(false));
                }
                catch (OperationCanceledException exception) when (exception.CancellationToken.IsCancellationRequested)
                {
                    completion.TrySetCanceled(caller.IsCancellationRequested ? caller : exception.CancellationToken);
                }
                catch (Exception exception)
                {
                    completion.TrySetException(exception);
                }
            }));

            return completion.Task;
        }

        /// <summary>Checks the connection that owns an operation, including during opening.</summary>
        /// <param name="lifetime">The captured lifetime.</param>
        /// <returns>Whether the operation belongs to the current connection.</returns>
        private bool IsCurrent(CancellationToken lifetime)
        {
            lock (this.admission)
            {
                return this.connection?.Token == lifetime;
            }
        }

        /// <summary>Maps failures at the session boundary without mistaking closure for caller cancellation.</summary>
        /// <typeparam name="T">The operation result.</typeparam>
        /// <param name="work">The queued operation.</param>
        /// <param name="lifetime">The admitted connection.</param>
        /// <param name="caller">The caller's token.</param>
        /// <returns>The result or the classified error.</returns>
        private async Task<ErrorOr<T>> CompleteAsync<T>(Task<ErrorOr<T>> work, CancellationToken lifetime, CancellationToken caller)
        {
            try
            {
                return await work.ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                return this.IsCurrent(lifetime) ? this.ToError(exception, caller) : SessionErrors.Closed;
            }
        }
    }
}
