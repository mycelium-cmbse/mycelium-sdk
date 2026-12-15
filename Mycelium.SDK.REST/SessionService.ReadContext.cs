// ------------------------------------------------------------------------------------------------
//  <copyright file="SessionService.ReadContext.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.REST
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;

    using SysML2.NET.Dal;

    using SySML2.NET.REST;

    public sealed partial class SessionService
    {
        /// <summary>Pins callbacks to one client while routing mutations back to the session reader.</summary>
        private sealed class ConnectionContext : ISessionContext
        {
            /// <summary>The owning session.</summary>
            private readonly SessionService owner;

            /// <summary>Creates a context for one successful opening.</summary>
            /// <param name="owner">The session that admits mutations.</param>
            /// <param name="client">The client for this connection.</param>
            /// <param name="lifetime">The token retired on closure or replacement.</param>
            public ConnectionContext(SessionService owner, IPsmApiClient client, CancellationToken lifetime)
            {
                this.owner = owner;
                this.Client = client;
                this.Lifetime = lifetime;
            }

            /// <summary>Gets the cancellation token for this connection.</summary>
            public CancellationToken Lifetime { get; }

            /// <summary>Gets the client captured at opening.</summary>
            public IPsmApiClient Client { get; }

            /// <summary>Gets the assembler while this connection owns it.</summary>
            /// <exception cref="InvalidOperationException">The connection has been retired.</exception>
            public IAssembler Assembler => this.Revision != null ? this.owner.Assembler : throw new InvalidOperationException("The session is closed.");

            /// <summary>Gets the loaded branch for this connection.</summary>
            public (Guid ProjectId, Guid BranchId)? CurrentBranch => this.Revision?.Branch is { } branch ? (branch.ProjectId, branch.BranchId) : null;

            /// <summary>Gets the loaded commit for this connection.</summary>
            public (Guid ProjectId, Guid CommitId)? CurrentCommit => this.Revision?.Commit;

            /// <summary>Gets the most recent revision belonging to this connection.</summary>
            private ModelRevision Revision => this.owner.QueryModel() is { } revision && revision.Context == this ? revision : null;

            /// <summary>Queues branch loading after previously admitted model operations.</summary>
            /// <param name="projectId">The project identity.</param>
            /// <param name="branchId">The branch identity.</param>
            /// <param name="cancellationToken">The caller's token.</param>
            /// <returns>The completion of loading, which ExecuteAsync maps to the existing session error surface.</returns>
            /// <exception cref="ArgumentException">A project or branch identity is empty.</exception>
            /// <exception cref="InvalidOperationException">The session is closed, a page repeats or assembly fails and invalidates the revision.</exception>
            /// <exception cref="OperationCanceledException">The connection is retired or loading is cancelled.</exception>
            public Task LoadBranchHead(Guid projectId, Guid branchId, CancellationToken cancellationToken)
            {
                lock (this.owner.admission)
                {
                    this.RequireCurrent();
                    return this.owner.LoadBranchHead(projectId, branchId, cancellationToken);
                }
            }

            /// <summary>Queues detached loading and clears the branch target on successful completion.</summary>
            /// <param name="projectId">The project identity.</param>
            /// <param name="commitId">The commit identity.</param>
            /// <param name="cancellationToken">The caller's token.</param>
            /// <returns>The completion of loading the commit.</returns>
            /// <exception cref="ArgumentException">A project or commit identity is empty.</exception>
            /// <exception cref="InvalidOperationException">The session is closed, a page repeats or assembly fails and invalidates the revision.</exception>
            /// <exception cref="OperationCanceledException">The connection is retired or loading is cancelled.</exception>
            public Task LoadCommit(Guid projectId, Guid commitId, CancellationToken cancellationToken)
            {
                lock (this.owner.admission)
                {
                    this.RequireCurrent();
                    return this.owner.LoadCommit(projectId, commitId, cancellationToken);
                }
            }

            /// <summary>Queues a native commit application and publishes its revision without synthesizing a transport notification.</summary>
            /// <param name="projectId">The loaded project identifier.</param>
            /// <param name="branchId">The branch the commit belongs to.</param>
            /// <param name="commitId">The commit to apply.</param>
            /// <param name="parents">The parent identifiers, empty for an initial commit.</param>
            /// <param name="cancellationToken">The admission and retrieval cancellation token.</param>
            /// <returns>The native application result, including stale reads.</returns>
            /// <exception cref="ArgumentNullException">The parent collection is null.</exception>
            /// <exception cref="ArgumentException">An identifier is empty or the changes have invalid identities.</exception>
            /// <exception cref="InvalidOperationException">The session is closed, the project is not loaded, a cursor repeats or assembly fails and invalidates the revision.</exception>
            /// <exception cref="NotSupportedException">A change cannot be assembled as an element.</exception>
            /// <exception cref="OperationCanceledException">The connection is retired or application is cancelled.</exception>
            public Task<CommitApplication> ApplyCommit(Guid projectId, Guid branchId, Guid commitId, IReadOnlyList<Guid> parents, CancellationToken cancellationToken)
            {
                lock (this.owner.admission)
                {
                    this.RequireCurrent();
                    return this.owner.ApplyCommit(projectId, branchId, commitId, parents, cancellationToken);
                }
            }

            /// <summary>Rejects late callbacks before they can submit work to a new connection.</summary>
            /// <exception cref="OperationCanceledException">The connection has been retired.</exception>
            private void RequireCurrent()
            {
                if (this.Revision == null)
                {
                    throw new OperationCanceledException(this.Lifetime);
                }
            }
        }
    }
}
