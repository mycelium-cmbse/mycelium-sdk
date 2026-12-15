// ------------------------------------------------------------------------------------------------
//  <copyright file="SessionService.Model.cs" company="Starion Group S.A.">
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
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;

    using ErrorOr;

    using Microsoft.Extensions.Logging;

    using SysML2.NET.Dal;

    using SySML2.NET.REST;

    public sealed partial class SessionService
    {
        /// <summary>The immutable completed metadata published by the single queue reader.</summary>
        private ModelRevision model;

        /// <summary>Gets the borrowed native assembler, shared by loading and notification application.</summary>
        public IAssembler Assembler => this.session.Assembler;

        /// <summary>Gets the native client of the current connection.</summary>
        public IPsmApiClient Client => this.QueryModel()?.Context.Client;

        /// <summary>Gets the last completed branch target without blocking model processing.</summary>
        public SessionBranch ActiveBranch => this.QueryModel()?.Branch;

        /// <summary>Gets the branch represented by the last completed model revision.</summary>
        public (Guid ProjectId, Guid BranchId)? CurrentBranch => this.ActiveBranch is { } branch ? (branch.ProjectId, branch.BranchId) : null;

        /// <summary>Gets the project and commit of the last completed model revision.</summary>
        public (Guid ProjectId, Guid CommitId)? CurrentCommit => this.QueryModel()?.Commit;

        /// <summary>Queues branch loading after previously admitted model operations.</summary>
        /// <param name="projectId">The project identity.</param>
        /// <param name="branchId">The branch identity.</param>
        /// <param name="cancellationToken">The retrieval cancellation token.</param>
        /// <returns>The completion of loading, which ExecuteAsync maps to the existing session error surface.</returns>
        /// <exception cref="ArgumentException">A project or branch identity is empty.</exception>
        /// <exception cref="InvalidOperationException">The session is closed, a page repeats or assembly fails and invalidates the revision.</exception>
        /// <exception cref="OperationCanceledException">Loading is cancelled.</exception>
        public Task LoadBranchHead(Guid projectId, Guid branchId, CancellationToken cancellationToken)
        {
            ValidateIdentity(projectId, nameof(projectId));
            ValidateIdentity(branchId, nameof(branchId));
            return this.QueueLoadAsync(token => this.session.LoadBranchHead(projectId, branchId, token), cancellationToken);
        }

        /// <summary>Queues detached loading and clears the branch target on successful completion.</summary>
        /// <param name="projectId">The project identity.</param>
        /// <param name="commitId">The commit identity.</param>
        /// <param name="cancellationToken">The retrieval cancellation token.</param>
        /// <returns>The completion of loading the commit.</returns>
        /// <exception cref="ArgumentException">A project or commit identity is empty.</exception>
        /// <exception cref="InvalidOperationException">The session is closed, a page repeats or assembly fails and invalidates the revision.</exception>
        /// <exception cref="OperationCanceledException">Loading is cancelled.</exception>
        public Task LoadCommit(Guid projectId, Guid commitId, CancellationToken cancellationToken)
        {
            ValidateIdentity(projectId, nameof(projectId));
            ValidateIdentity(commitId, nameof(commitId));
            return this.QueueLoadAsync(token => this.session.LoadCommit(projectId, commitId, token), cancellationToken);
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
        /// <exception cref="OperationCanceledException">Application is cancelled.</exception>
        public Task<CommitApplication> ApplyCommit(Guid projectId, Guid branchId, Guid commitId, IReadOnlyList<Guid> parents, CancellationToken cancellationToken)
        {
            var parentIds = (parents ?? throw new ArgumentNullException(nameof(parents))).ToArray();
            return this.QueueModelAsync(token => this.session.ApplyCommit(projectId, branchId, commitId, parentIds, token), cancellationToken);
        }

        /// <summary>Applies a commit only on the specified loaded branch, in session order.</summary>
        /// <param name="projectId">The project identifier.</param>
        /// <param name="branchId">The branch the commit belongs to.</param>
        /// <param name="commitId">The commit identifier.</param>
        /// <param name="parents">The parent identifiers, empty for an initial commit.</param>
        /// <param name="onApplied">Called synchronously after revision publication and before the next mutation. Do not block on queued work.</param>
        /// <param name="cancellationToken">The caller's cancellation token.</param>
        /// <returns>The native disposition or a session, scope or delta error.</returns>
        /// <exception cref="ArgumentNullException">The parent collection or callback is null.</exception>
        public Task<ErrorOr<CommitApplication>> ApplyBranchCommitAsync(Guid projectId, Guid branchId, Guid commitId, IReadOnlyList<Guid> parents,
            Action onApplied, CancellationToken cancellationToken)
        {
            var parentIds = (parents ?? throw new ArgumentNullException(nameof(parents))).ToArray();
            var deliver = onApplied ?? throw new ArgumentNullException(nameof(onApplied));

            async Task<ErrorOr<CommitApplication>> ApplyAsync(CancellationToken token)
            {
                if (this.QueryModel() == null)
                {
                    return SessionErrors.NotOpen;
                }

                if (this.session.CurrentBranch != (projectId, branchId))
                {
                    return SessionErrors.ModelScope;
                }

                CommitApplication result;

                try
                {
                    result = await this.MutateAsync(inner => this.session.ApplyCommit(projectId, branchId, commitId, parentIds, inner), token).ConfigureAwait(false);
                }
                catch (Exception exception) when (exception is ArgumentException or NotSupportedException)
                {
                    return SessionErrors.InvalidDelta(exception);
                }

                if (result == CommitApplication.Applied)
                {
                    try
                    {
                        deliver();
                    }
                    catch (Exception exception)
                    {
                        this.logger.LogError(exception, "The commit completion callback failed");
                    }
                }

                return result;
            }

            lock (this.admission)
            {
                if (this.connection == null)
                {
                    return Task.FromResult<ErrorOr<CommitApplication>>(this.DisconnectedError);
                }

                var lifetime = this.connection.Token;
                return this.CompleteAsync(this.EnqueueAsync(ApplyAsync, lifetime, cancellationToken), lifetime, cancellationToken);
            }
        }

        /// <summary>Queues a native load on the model reader.</summary>
        /// <param name="load">The branch or commit load.</param>
        /// <param name="cancellationToken">The caller's token.</param>
        /// <returns>The completion of the queued load.</returns>
        private Task<Success> QueueLoadAsync(Func<CancellationToken, Task> load, CancellationToken cancellationToken)
        {
            return this.QueueModelAsync(async token =>
            {
                await load(token).ConfigureAwait(false);
                return Result.Success;
            }, cancellationToken);
        }

        /// <summary>Queues a Task-based native context operation.</summary>
        /// <typeparam name="T">The native result type.</typeparam>
        /// <param name="operation">The operation to serialize.</param>
        /// <param name="caller">The caller's token.</param>
        /// <returns>The native completion or failure.</returns>
        private Task<T> QueueModelAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken caller)
        {
            lock (this.admission)
            {
                if (this.connection == null)
                {
                    return this.disposed
                        ? Task.FromException<T>(new ObjectDisposedException(nameof(SessionService)))
                        : Task.FromException<T>(new InvalidOperationException("No session connection is open."));
                }

                return this.EnqueueAsync(token => this.MutateAsync(operation, token), this.connection.Token, caller);
            }
        }

        /// <summary>Mirrors native state even on interrupted assembly, without restoring a retired revision.</summary>
        /// <typeparam name="T">The operation result.</typeparam>
        /// <param name="operation">The native operation.</param>
        /// <param name="token">The linked token.</param>
        /// <returns>The result after publication.</returns>
        /// <exception cref="InvalidOperationException">No connection is open.</exception>
        /// <exception cref="OperationCanceledException">The caller cancelled or the connection was retired.</exception>
        private async Task<T> MutateAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            var current = this.QueryModel() ?? throw new InvalidOperationException("No session connection is open.");
            T result;

            try
            {
                result = await operation(token).ConfigureAwait(false);
            }
            finally
            {
                this.PublishNativeRevision(current);
            }

            if (!this.IsCurrent(current.Context.Lifetime))
            {
                throw new OperationCanceledException(current.Context.Lifetime);
            }

            return result;
        }

        /// <summary>Publishes the native branch and commit together only if the original revision still owns the connection.</summary>
        /// <param name="current">The revision captured before the mutation.</param>
        private void PublishNativeRevision(ModelRevision current)
        {
            if (this.QueryModel() != current)
            {
                return;
            }

            var scope = this.session.CurrentBranch;
            var branch = current.Branch;

            if (scope is not { } loaded)
            {
                branch = null;
            }
            else if (branch?.ProjectId != loaded.ProjectId || branch.BranchId != loaded.BranchId)
            {
                branch = new SessionBranch(loaded.ProjectId, loaded.BranchId);
            }

            var revision = this.session.Client != current.Context.Client ? null : new ModelRevision(current.Context, current.ServerAddress, branch, this.session.CurrentCommit);
            Interlocked.CompareExchange(ref this.model, revision, current);
        }

        /// <summary>Atomically publishes the reader's last complete revision.</summary>
        /// <param name="revision">The completed revision, or null after closure.</param>
        private void PublishRevision(ModelRevision revision) => Volatile.Write(ref this.model, revision);

        /// <summary>Reads the last immutable revision without blocking the processing loop.</summary>
        /// <returns>The last published revision, or null while disconnected.</returns>
        private ModelRevision QueryModel() => Volatile.Read(ref this.model);

        /// <summary>Rejects empty model target identities.</summary>
        /// <param name="identity">The supplied identity.</param>
        /// <param name="parameterName">The calling parameter name.</param>
        /// <exception cref="ArgumentException">The identity is empty.</exception>
        private static void ValidateIdentity(Guid identity, string parameterName)
        {
            if (identity == Guid.Empty)
            {
                throw new ArgumentException("A model target identity must be nonempty.", parameterName);
            }
        }

        /// <summary>Pairs the authoritative model revision with its native connection and optional stable branch target.</summary>
        private sealed class ModelRevision
        {
            /// <summary>Gets the native connection that supplied the model.</summary>
            public ConnectionContext Context { get; }

            /// <summary>Gets the completed connection address.</summary>
            public Uri ServerAddress { get; }

            /// <summary>Gets the branch target, or null for detached loading.</summary>
            public SessionBranch Branch { get; }

            /// <summary>Gets the commit represented by the graph, or null for an empty branch.</summary>
            public (Guid ProjectId, Guid CommitId)? Commit { get; }

            /// <summary>Creates a coherent revision snapshot without model payloads.</summary>
            /// <param name="context">The connection-scoped context.</param>
            /// <param name="serverAddress">The connection address.</param>
            /// <param name="branch">The stable branch target.</param>
            /// <param name="commit">The native project and commit.</param>
            public ModelRevision(ConnectionContext context, Uri serverAddress, SessionBranch branch = null, (Guid ProjectId, Guid CommitId)? commit = null)
            {
                this.Context = context;
                this.ServerAddress = serverAddress;
                this.Branch = branch;
                this.Commit = commit;
            }
        }
    }
}
