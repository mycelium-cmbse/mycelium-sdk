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
    using System.Reactive.Concurrency;
    using System.Reactive.Linq;
    using System.Reactive.Subjects;
    using System.Threading;
    using System.Threading.Tasks;

    using ErrorOr;

    public sealed partial class SessionService
    {
        /// <summary>The single stream of cold operations admitted by this session.</summary>
        private readonly Subject<IObservable<Unit>> pendingOperations = new();

        /// <summary>Serializes concurrent producers without executing model work on a producer's call stack.</summary>
        private readonly ISubject<IObservable<Unit>> operationWriter;

        /// <summary>Owns the single-reader processing subscription until shutdown finishes.</summary>
        private readonly IDisposable operationProcessing;

        /// <summary>Completes after the final close and processing-subscription cleanup.</summary>
        private readonly TaskCompletionSource<bool> shutdownComplete = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Prevents admission after disposal is requested.</summary>
        private int disposeRequested;

        /// <summary>Stops admission, cancels unstarted work and closes the connection after the active operation finishes.</summary>
        public void Dispose()
        {
            if (Interlocked.Exchange(ref this.disposeRequested, 1) != 0)
            {
                return;
            }

            this.operationWriter.OnNext(Observable.Defer(() =>
            {
                try
                {
                    this.CloseCore();
                }
                catch (Exception exception)
                {
                    this.ToError(exception, CancellationToken.None);
                }

                return Observable.Empty<Unit>();
            }));
            this.operationWriter.OnCompleted();
        }

        /// <summary>Stops admission and awaits model release and queue cleanup.</summary>
        /// <returns>The completion of shutdown, including an active operation admitted before disposal.</returns>
        public ValueTask DisposeAsync()
        {
            this.Dispose();
            return new ValueTask(this.shutdownComplete.Task);
        }

        /// <summary>Enqueues an error-returning operation and classifies an admission or execution failure once.</summary>
        /// <typeparam name="T">The successful operation result.</typeparam>
        /// <param name="operation">The operation to execute on the processing loop.</param>
        /// <param name="cancellationToken">The token checked before execution.</param>
        /// <returns>The queued result or the existing session error.</returns>
        private async Task<ErrorOr<T>> QueueRequestAsync<T>(Func<Task<ErrorOr<T>>> operation, CancellationToken cancellationToken)
        {
            try
            {
                return await this.QueueAsync(operation, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                return this.ToError(exception, cancellationToken);
            }
        }

        /// <summary>Admits one cold operation whose completion cannot fault the processing stream.</summary>
        /// <typeparam name="T">The operation result type.</typeparam>
        /// <param name="operation">The work executed by the single reader.</param>
        /// <param name="cancellationToken">The token checked when the operation reaches the reader.</param>
        /// <returns>The operation's asynchronously completed result.</returns>
        private Task<T> QueueAsync<T>(Func<Task<T>> operation, CancellationToken cancellationToken)
        {
            if (Volatile.Read(ref this.disposeRequested) != 0)
            {
                return Task.FromException<T>(new ObjectDisposedException(nameof(SessionService)));
            }

            var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            var admission = 0;
            var work = Observable.FromAsync(async () =>
            {
                if (Interlocked.CompareExchange(ref admission, 1, 0) != 0)
                {
                    return;
                }

                try
                {
                    var admittedOperation = (Volatile.Read(ref this.disposeRequested) == 0 ? operation : null)
                        ?? throw new ObjectDisposedException(nameof(SessionService));

                    cancellationToken.ThrowIfCancellationRequested();
                    completion.TrySetResult(await admittedOperation().ConfigureAwait(false));
                }
                catch (OperationCanceledException exception) when (exception.CancellationToken.IsCancellationRequested)
                {
                    completion.TrySetCanceled(exception.CancellationToken);
                }
                catch (Exception exception)
                {
                    completion.TrySetException(exception);
                }
            });

            try
            {
                this.operationWriter.OnNext(work);
            }
            catch (ObjectDisposedException exception)
            {
                if (Interlocked.CompareExchange(ref admission, 2, 0) == 0)
                {
                    completion.TrySetException(exception);
                }
            }

            if (Volatile.Read(ref this.disposeRequested) != 0 && Interlocked.CompareExchange(ref admission, 2, 0) == 0)
            {
                completion.TrySetException(new ObjectDisposedException(nameof(SessionService)));
            }

            return completion.Task;
        }
    }
}
