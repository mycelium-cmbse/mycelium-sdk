// ------------------------------------------------------------------------------------------------
//  <copyright file="ModelChangeNotifierService.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.REST
{
    using System;
    using System.Reactive.Disposables;
    using System.Reactive.Linq;
    using System.Threading;
    using System.Threading.Tasks;

    using ErrorOr;

    using Microsoft.Extensions.Logging;

    using SySML2.NET.REST;

    /// <summary>
    /// Applies transport notifications to the branch loaded by the session.
    /// </summary>
    public sealed class ModelChangeNotifierService : IModelChangeNotifierService
    {
        /// <summary>
        /// The session that owns the queue and model.
        /// </summary>
        private readonly ISessionService session;

        /// <summary>
        /// Reports failures of individual subscribers.
        /// </summary>
        private readonly ILogger<ModelChangeNotifierService> logger;

        /// <summary>
        /// Delivers each notification to its independently guarded subscribers.
        /// </summary>
        private event Action<ModelChangeNotification> applied;

        /// <summary>
        /// Creates a notifier for one session.
        /// </summary>
        /// <param name="session">The borrowed model session.</param>
        /// <param name="logger">The subscriber failure logger.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public ModelChangeNotifierService(ISessionService session, ILogger<ModelChangeNotifierService> logger)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.Applied = Observable.Create<ModelChangeNotification>(this.Subscribe);
        }

        /// <summary>
        /// Gets the head of the last published revision.
        /// </summary>
        public Guid? LocalHead => this.session.CurrentCommit?.CommitId;

        /// <summary>
        /// Gets notifications delivered after publication and before the next mutation.
        /// </summary>
        /// <remarks>
        /// If a subscriber throws, Rx detaches that subscription. The exception is logged and delivery continues to the remaining subscribers.
        /// Closing the session retires the revision immediately:
        /// later subscribers skip that notification, but the result remains applied.
        /// Subscribers may enqueue work but must not block waiting for the queue.
        /// </remarks>
        public IObservable<ModelChangeNotification> Applied { get; }

        /// <summary>
        /// Applies one notification in session order.
        /// </summary>
        /// <param name="notification">The transport-delivered change.</param>
        /// <param name="cancellationToken">The admission and retrieval cancellation token.</param>
        /// <returns>The application disposition or a session, scope or payload error.</returns>
        /// <exception cref="ArgumentNullException">The notification is null.</exception>
        public async Task<ErrorOr<ModelChangeApplication>> ApplyAsync(ModelChangeNotification notification, CancellationToken cancellationToken = default)
        {
            var change = notification ?? throw new ArgumentNullException(nameof(notification));
            return await this.session.MutateAsync<ModelChangeApplication>(async (context, token) =>
            {
                if (context.CurrentBranch != (change.ProjectId, change.BranchId))
                {
                    return SessionErrors.ModelScope;
                }

                CommitApplication result;
                try
                {
                    result = await context.ApplyCommit(change.ProjectId, change.BranchId, change.CommitId, change.Parents, token).ConfigureAwait(false);
                }
                catch (Exception exception) when (exception is ArgumentException or NotSupportedException)
                {
                    return SessionErrors.InvalidDelta(exception);
                }

                switch (result)
                {
                    case CommitApplication.Applied:
                        this.applied?.Invoke(change);
                        return ModelChangeApplication.Applied;
                    case CommitApplication.AlreadyApplied:
                        return ModelChangeApplication.AlreadyApplied;
                    case CommitApplication.CatchUpRequired:
                        return ModelChangeApplication.CatchUpRequired;
                    case CommitApplication.Stale:
                        return SessionErrors.Stale;
                    default:
                        return SessionErrors.Failed(new InvalidOperationException($"Unexpected commit application result: {result}."));
                }
            }, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Isolates one subscriber from the others and from the application result.
        /// </summary>
        /// <param name="observer">The subscriber.</param>
        /// <returns>The subscription owned by the caller.</returns>
        private IDisposable Subscribe(IObserver<ModelChangeNotification> observer)
        {
            void Deliver(ModelChangeNotification change)
            {
                if (this.session.CurrentCommit != (change.ProjectId, change.CommitId))
                {
                    return;
                }

                try
                {
                    observer.OnNext(change);
                }
                catch (Exception exception)
                {
                    this.logger.LogError(exception, "A subscriber failed while observing commit {CommitId}", change.CommitId);
                }
            }

            this.applied += Deliver;
            return Disposable.Create(() => this.applied -= Deliver);
        }
    }
}
