// ------------------------------------------------------------------------------------------------
//  <copyright file="IModelChangeNotifierService.cs" company="Starion Group S.A.">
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

    /// <summary>
    /// Applies notifications to the model owned by the session, without UI scheduling or transport ownership.
    /// </summary>
    public interface IModelChangeNotifierService
    {
        /// <summary>
        /// Gets notifications published after synchronization and head advancement on the applying continuation thread.
        /// </summary>
        /// <remarks>
        /// If a subscriber throws, Rx detaches that subscription. The exception is logged and delivery continues to the remaining subscribers.
        /// Closing the session retires the revision immediately:
        /// later subscribers skip that notification, but the result remains applied.
        /// Subscribers run synchronously on the session reader. They may read the model and enqueue work but must not
        /// block waiting for queued mutations or disposal. Hosts marshal UI work and dispose their subscriptions.
        /// </remarks>
        IObservable<ModelChangeNotification> Applied { get; }

        /// <summary>
        /// Gets the commit represented by the local graph, or null for an unloaded or empty model.
        /// </summary>
        Guid? LocalHead { get; }

        /// <summary>
        /// Applies a direct successor once, or signals that ordered catch-up is required without mutating the graph.
        /// </summary>
        /// <param name="notification">The transport-delivered commit metadata.</param>
        /// <param name="cancellationToken">The token that cancels admission or retrieval before synchronization.</param>
        /// <returns>The application disposition or a session, scope or payload error.</returns>
        /// <exception cref="ArgumentNullException">The notification is null.</exception>
        /// <remarks>
        /// CatchUpRequired leaves the graph untouched for missing or multiple parents; the caller must retain and route the notification to ordered catch-up.
        /// A superseded read returns a Model.Stale conflict; retry against the current revision.
        /// Deferral and catch-up are not part of this operation.
        /// </remarks>
        Task<ErrorOr<ModelChangeApplication>> ApplyAsync(ModelChangeNotification notification, CancellationToken cancellationToken = default);
    }
}
