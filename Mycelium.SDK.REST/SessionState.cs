// ------------------------------------------------------------------------------------------------
//  <copyright file="SessionState.cs" company="Starion Group S.A.">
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

    using ErrorOr;

    using Microsoft.Extensions.Logging;

    using SySML2.NET.REST;

    /// <summary>
    /// One immutable publication of the connection lifetime, pinned client and native revision.
    /// </summary>
    /// <remarks>Reference identity, not equality of commit IDs, determines whether publication is still valid.</remarks>
    internal sealed class SessionState
    {
        /// <summary>
        /// The disconnected state, which permits reopening.
        /// </summary>
        public static readonly SessionState Closed = new();

        /// <summary>
        /// The terminal state, which cannot be replaced.
        /// </summary>
        public static readonly SessionState Disposed = new();

        /// <summary>
        /// The cancellation source shared by every revision of one opening.
        /// </summary>
        private readonly CancellationTokenSource source;

        /// <summary>
        /// Creates a disconnected state or captures a revision of an existing lifetime.
        /// </summary>
        /// <param name="source">The connection owner, absent when closed.</param>
        /// <param name="context">The client pinned at opening.</param>
        /// <param name="address">The published address.</param>
        /// <param name="branch">The loaded branch, including an empty branch.</param>
        /// <param name="commit">The synchronized commit, if any.</param>
        /// <param name="lifetime">The stable token, accessible even after retirement.</param>
        private SessionState(CancellationTokenSource source = null, ConnectionContext context = null, Uri address = null,
            (Guid, Guid)? branch = null, (Guid, Guid)? commit = null, CancellationToken lifetime = default)
        {
            this.source = source;
            this.Lifetime = lifetime;
            this.Context = context;
            this.ServerAddress = address;
            this.Branch = branch;
            this.Commit = commit;
        }

        /// <summary>
        /// Gets the identity and cancellation signal of this opening.
        /// </summary>
        public CancellationToken Lifetime { get; }

        /// <summary>
        /// Gets the pinned context, absent until opening succeeds.
        /// </summary>
        public ConnectionContext Context { get; }

        /// <summary>
        /// Gets the published server address.
        /// </summary>
        public Uri ServerAddress { get; }

        /// <summary>
        /// Gets the native branch at publication.
        /// </summary>
        public (Guid ProjectId, Guid BranchId)? Branch { get; }

        /// <summary>
        /// Gets the native head at publication.
        /// </summary>
        public (Guid ProjectId, Guid CommitId)? Commit { get; }

        /// <summary>
        /// Gets the error to report when no connection can accept work.
        /// </summary>
        public Error DisconnectedError => this == Disposed ? SessionErrors.Failed(new ObjectDisposedException(nameof(SessionService))) : SessionErrors.NotOpen;

        /// <summary>
        /// Reserves a distinct lifetime before opening runs.
        /// </summary>
        /// <returns>An unpublished connection.</returns>
        public static SessionState Opening()
        {
            var source = new CancellationTokenSource();
            return new SessionState(source, lifetime: source.Token);
        }

        /// <summary>
        /// Captures the successfully opened client.
        /// </summary>
        /// <param name="context">The pinned connection.</param>
        /// <param name="address">The server address.</param>
        /// <returns>The connected state before loading a model.</returns>
        public SessionState Opened(ConnectionContext context, Uri address) => new(this.source, context, address, lifetime: this.Lifetime);

        /// <summary>
        /// Captures the native state after a mutation, including invalidation on failure.
        /// </summary>
        /// <param name="session">The native session on the reader.</param>
        /// <returns>The updated revision, or an unpublished connection if the native client was lost.</returns>
        public SessionState Snapshot(ISession session) => session.Client == this.Context.Client
            ? new SessionState(this.source, this.Context, this.ServerAddress, session.CurrentBranch, session.CurrentCommit, this.Lifetime)
            : new SessionState(this.source, lifetime: this.Lifetime);

        /// <summary>
        /// Cancels retired work outside admission so callbacks may reenter the service.
        /// </summary>
        /// <param name="logger">Reports cancellation callback failures.</param>
        public void Cancel(ILogger logger)
        {
            using (this.source)
            {
                try
                {
                    this.source?.Cancel();
                }
                catch (AggregateException exception)
                {
                    logger.LogError(exception, "A session cancellation callback failed");
                }
            }
        }
    }
}
