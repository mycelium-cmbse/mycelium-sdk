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
    using System.Threading;
    using System.Threading.Tasks;

    using ErrorOr;

    /// <summary>Exposes the notification capability of the shared session without another head or graph owner.</summary>
    public sealed class ModelChangeNotifierService : IModelChangeNotifierService
    {
        /// <summary>The session that owns scope, synchronization and publication.</summary>
        private readonly IModelSessionService session;

        /// <summary>Gets the session's applied stream without retaining model payloads.</summary>
        public IObservable<ModelChangeNotification> Applied => this.session.Applied;

        /// <summary>Gets the session's authoritative local head.</summary>
        public Guid? LocalHead => this.session.LocalHead;

        /// <summary>Creates a notification boundary borrowing the existing session.</summary>
        /// <param name="session">The shared model session.</param>
        /// <exception cref="ArgumentNullException">The session is null.</exception>
        public ModelChangeNotifierService(IModelSessionService session)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
        }

        /// <summary>Applies through the session without scheduling onto a UI thread.</summary>
        /// <param name="notification">The commit metadata.</param>
        /// <param name="cancellationToken">The retrieval cancellation token.</param>
        /// <returns>The session's application disposition or errors unchanged.</returns>
        /// <exception cref="ArgumentNullException">The notification is null.</exception>
        public Task<ErrorOr<ModelChangeApplication>> ApplyAsync(ModelChangeNotification notification, CancellationToken cancellationToken = default)
        {
            return this.session.ApplyAsync(notification, cancellationToken);
        }
    }
}
