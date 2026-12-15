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

    using SysML2.NET.Dal;

    using SySML2.NET.REST;

    using Error = ErrorOr.Error;

    public sealed partial class SessionService
    {
        /// <summary>The immutable completed metadata published by the single queue reader.</summary>
        private ModelRevision model;

        /// <summary>Publishes only metadata, never DTO payloads, to subscriber-owned subscriptions.</summary>
        private event Action<ModelChangeNotification> modelChangeApplied;

        /// <summary>Gets the borrowed native assembler, shared by loading and notification application.</summary>
        public IAssembler Assembler => this.session.Assembler;

        /// <summary>Gets the native client of the current connection.</summary>
        public IPsmApiClient Client => this.QueryModel()?.Client;

        /// <summary>Gets the last completed branch target without blocking model processing.</summary>
        public SessionBranch ActiveBranch => this.QueryModel()?.Branch;

        /// <summary>Gets the branch represented by the last completed model revision.</summary>
        public (Guid ProjectId, Guid BranchId)? CurrentBranch => this.ActiveBranch is { } branch ? (branch.ProjectId, branch.BranchId) : null;

        /// <summary>Gets the project and commit of the last completed model revision.</summary>
        public (Guid ProjectId, Guid CommitId)? CurrentCommit => this.QueryModel()?.Commit;

        /// <summary>Gets the last completed model head without waiting for the processing loop.</summary>
        public Guid? LocalHead => this.CurrentCommit?.CommitId;

        /// <summary>Gets changes published synchronously after graph and head advancement, with no scheduler or replay buffer.</summary>
        /// <remarks>Subscribers may enqueue follow-up work but must not synchronously wait for a future queue item.</remarks>
        public IObservable<ModelChangeNotification> Applied { get; }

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
            return this.QueueLoadAsync(() => this.session.LoadBranchHead(projectId, branchId, cancellationToken), cancellationToken);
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
            return this.QueueLoadAsync(() => this.session.LoadCommit(projectId, commitId, cancellationToken), cancellationToken);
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
            return this.QueueAsync(() => this.ApplyNativeAsync(projectId, branchId, commitId, parentIds, cancellationToken), cancellationToken);
        }

        /// <summary>Applies an in-order commit once through the existing changes route and shared assembler.</summary>
        /// <param name="notification">The commit metadata.</param>
        /// <param name="cancellationToken">The admission and retrieval cancellation token.</param>
        /// <returns>The disposition, or a request, scope or invalid-payload error.</returns>
        /// <exception cref="ArgumentNullException">The notification is null.</exception>
        public Task<ErrorOr<ModelChangeApplication>> ApplyAsync(ModelChangeNotification notification, CancellationToken cancellationToken = default)
        {
            var change = notification ?? throw new ArgumentNullException(nameof(notification));
            return this.QueueRequestAsync(() => this.ApplyCoreAsync(change, cancellationToken), cancellationToken);
        }

        /// <summary>Processes one notification on the sole model writer.</summary>
        /// <param name="change">The announced commit.</param>
        /// <param name="cancellationToken">The retrieval cancellation token.</param>
        /// <returns>The application disposition or error.</returns>
        private async Task<ErrorOr<ModelChangeApplication>> ApplyCoreAsync(ModelChangeNotification change, CancellationToken cancellationToken)
        {
            if (!this.IsOpen)
            {
                return SessionErrors.NotOpen;
            }

            if (this.session.CurrentBranch != (change.ProjectId, change.BranchId))
            {
                return Error.Conflict("Model.Scope", "The notification does not target the loaded session branch.");
            }

            CommitApplication result;

            try
            {
                result = await this.ApplyNativeAsync(change.ProjectId, change.BranchId, change.CommitId, change.Parents, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is ArgumentException or NotSupportedException)
            {
                return Error.Validation("Model.InvalidDelta", exception.Message);
            }

            switch (result)
            {
                case CommitApplication.Applied:
                    this.modelChangeApplied?.Invoke(change);
                    return ModelChangeApplication.Applied;
                case CommitApplication.AlreadyApplied:
                    return ModelChangeApplication.AlreadyApplied;
                case CommitApplication.CatchUpRequired:
                    return ModelChangeApplication.CatchUpRequired;
                case CommitApplication.Stale:
                    return Error.Conflict("Model.Stale", "The loaded revision changed during retrieval. Retry against the current head.");
                default:
                    throw new InvalidOperationException($"Unexpected commit application result: {result}.");
            }
        }

        /// <summary>Applies a commit on the queue reader and mirrors the native revision even after interrupted assembly.</summary>
        /// <param name="projectId">The project identifier.</param>
        /// <param name="branchId">The branch identifier.</param>
        /// <param name="commitId">The commit identifier.</param>
        /// <param name="parents">The commit parents.</param>
        /// <param name="cancellationToken">The retrieval cancellation token.</param>
        /// <returns>The native disposition.</returns>
        private async Task<CommitApplication> ApplyNativeAsync(Guid projectId, Guid branchId, Guid commitId, IReadOnlyList<Guid> parents, CancellationToken cancellationToken)
        {
            try
            {
                return await this.session.ApplyCommit(projectId, branchId, commitId, parents, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                this.PublishNativeRevision();
            }
        }

        /// <summary>Queues a native load and mirrors any revision invalidation before completing the operation.</summary>
        /// <param name="load">The branch or commit load.</param>
        /// <param name="cancellationToken">The admission cancellation token.</param>
        /// <returns>The completion of the queued load.</returns>
        private Task<Success> QueueLoadAsync(Func<Task> load, CancellationToken cancellationToken)
        {
            return this.QueueAsync(async () =>
            {
                if (!this.IsOpen)
                {
                    throw new InvalidOperationException("No session connection is open.");
                }

                try
                {
                    await load().ConfigureAwait(false);
                    return Result.Success;
                }
                finally
                {
                    this.PublishNativeRevision();
                }
            }, cancellationToken);
        }

        /// <summary>Publishes the native branch and commit together, preserving the target while its head advances.</summary>
        private void PublishNativeRevision()
        {
            if (this.session.Client is not { } client)
            {
                this.PublishRevision(null);
                return;
            }

            var scope = this.session.CurrentBranch;
            var branch = this.ActiveBranch;

            if (scope is not { } loaded)
            {
                branch = null;
            }
            else if (branch?.ProjectId != loaded.ProjectId || branch.BranchId != loaded.BranchId)
            {
                branch = new SessionBranch(loaded.ProjectId, loaded.BranchId);
            }

            this.PublishRevision(new ModelRevision(client, this.ServerAddress, branch, this.session.CurrentCommit));
        }

        /// <summary>Allows delivery only while the applied revision is still current.</summary>
        /// <param name="notification">The notification to deliver.</param>
        /// <returns>Whether the subscriber may observe this revision.</returns>
        private bool IsAppliedModelCurrent(ModelChangeNotification notification)
        {
            var current = this.QueryModel();
            return Volatile.Read(ref this.disposeRequested) == 0 && current?.Commit == (notification.ProjectId, notification.CommitId)
                && current.Branch?.BranchId == notification.BranchId;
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
            public IPsmApiClient Client { get; }

            /// <summary>Gets the completed connection address.</summary>
            public Uri ServerAddress { get; }

            /// <summary>Gets the branch target, or null for detached loading.</summary>
            public SessionBranch Branch { get; }

            /// <summary>Gets the commit represented by the graph, or null for an empty branch.</summary>
            public (Guid ProjectId, Guid CommitId)? Commit { get; }

            /// <summary>Creates a coherent revision snapshot without model payloads.</summary>
            /// <param name="client">The native connection.</param>
            /// <param name="serverAddress">The connection address.</param>
            /// <param name="branch">The stable branch target.</param>
            /// <param name="commit">The native project and commit.</param>
            public ModelRevision(IPsmApiClient client, Uri serverAddress, SessionBranch branch = null, (Guid ProjectId, Guid CommitId)? commit = null)
            {
                this.Client = client;
                this.ServerAddress = serverAddress;
                this.Branch = branch;
                this.Commit = commit;
            }
        }
    }
}
