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

    using SysML2.NET.Core.DTO.Root.Elements;
    using SysML2.NET.Dal;
    using SysML2.NET.PSM.DTO;

    using SySML2.NET.REST;

    using Error = ErrorOr.Error;

    public sealed partial class SessionService
    {
        /// <summary>The commit identities already represented in the current loaded model.</summary>
        private readonly HashSet<Guid> appliedCommits = [];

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

        /// <summary>Gets the project and commit of the last completed model revision.</summary>
        /// <remarks>The native connection's initial-load cache is not used as revision authority after delta application.</remarks>
        public (Guid ProjectId, Guid CommitId)? CurrentCommit => this.QueryModel() is { ProjectId: { } projectId, Head: { } head } ? (projectId, head) : null;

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
        /// <exception cref="InvalidOperationException">The connection is closed or changes while loading.</exception>
        public Task LoadBranchHead(Guid projectId, Guid branchId, CancellationToken cancellationToken)
        {
            ValidateIdentity(projectId, nameof(projectId));
            ValidateIdentity(branchId, nameof(branchId));
            return this.QueueAsync(async () =>
            {
                var client = this.QueryOpenModelClient();
                var branch = await client.GetBranchesByProjectAndIdAsync(projectId, branchId, cancellationToken).ConfigureAwait(false);
                await this.LoadModelAsync(client, projectId, new SessionBranch(projectId, branchId), branch.Head, cancellationToken).ConfigureAwait(false);
                return Result.Success;
            }, cancellationToken);
        }

        /// <summary>Queues detached loading and clears the branch target on successful completion.</summary>
        /// <param name="projectId">The project identity.</param>
        /// <param name="commitId">The commit identity.</param>
        /// <param name="cancellationToken">The retrieval cancellation token.</param>
        /// <returns>The completion of loading the commit.</returns>
        /// <exception cref="ArgumentException">A project or commit identity is empty.</exception>
        /// <exception cref="InvalidOperationException">The connection is closed or changes while loading.</exception>
        public Task LoadCommit(Guid projectId, Guid commitId, CancellationToken cancellationToken)
        {
            ValidateIdentity(projectId, nameof(projectId));
            ValidateIdentity(commitId, nameof(commitId));
            return this.QueueAsync(async () =>
            {
                await this.LoadModelAsync(this.QueryOpenModelClient(), projectId, null, commitId, cancellationToken).ConfigureAwait(false);
                return Result.Success;
            }, cancellationToken);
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
            var current = this.QueryModel();

            if (!this.IsOpen)
            {
                return SessionErrors.NotOpen;
            }

            if (current.Branch == null || current.ProjectId != change.ProjectId || current.Branch.BranchId != change.BranchId)
            {
                return Error.Conflict("Model.Scope", "The notification does not target the loaded session branch.");
            }

            if (this.appliedCommits.Contains(change.CommitId))
            {
                return ModelChangeApplication.AlreadyApplied;
            }

            if (current.Head is { } head ? change.Parents.Count != 1 || change.Parents[0] != head : change.Parents.Count != 0)
            {
                return ModelChangeApplication.CatchUpRequired;
            }

            var read = await this.ReadPagesAsync(token => current.Client.GetChangesByProjectCommitAsync(change.ProjectId, change.CommitId, cancellationToken: token),
                (parameters, token) => current.Client.GetChangesByProjectCommitAsync(change.ProjectId, change.CommitId, parameters, token), null, cancellationToken).ConfigureAwait(false);

            if (read.IsError)
            {
                return read.Errors;
            }

            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                var applied = this.SynchronizeChange(read.Value);

                if (applied.IsError)
                {
                    return applied.Errors;
                }

                this.PublishRevision(new ModelRevision(current.Client, current.ServerAddress, current.ProjectId, current.Branch, change.CommitId));
                this.appliedCommits.Add(change.CommitId);
                this.modelChangeApplied?.Invoke(change);
                return ModelChangeApplication.Applied;
            }
            finally
            {
                if (read.Value is List<DataVersion> ownedVersions)
                {
                    ownedVersions.Clear();
                }
            }
        }

        /// <summary>Qualifies observer delivery against disposal without waiting for model processing.</summary>
        /// <param name="notification">The metadata of the already applied commit.</param>
        /// <returns>Whether the subscriber can still read the model represented by the notification.</returns>
        private bool IsAppliedModelCurrent(ModelChangeNotification notification)
        {
            var current = this.QueryModel();
            return Volatile.Read(ref this.disposeRequested) == 0 && current?.Head == notification.CommitId
                && current.ProjectId == notification.ProjectId && current.Branch?.BranchId == notification.BranchId;
        }

        /// <summary>Validates an entire delta before touching the assembler and releases all payload references afterward.</summary>
        /// <param name="versions">The transient change records.</param>
        /// <returns>Success or a payload/assembler failure without an Applied emission.</returns>
        private ErrorOr<Success> SynchronizeChange(IReadOnlyList<DataVersion> versions)
        {
            IElement[] elements = [];
            var identities = new HashSet<Guid>();

            try
            {
                foreach (var version in versions)
                {
                    if (version?.Identity == null || version.Identity.Id == Guid.Empty || !identities.Add(version.Identity.Id)
                        || version.Payload != null && (version.Payload is not IElement element || element.Id != version.Identity.Id))
                    {
                        return Error.Validation("Model.InvalidDelta", "A delta must contain unique model identities and matching element payloads or explicit deletions.");
                    }
                }

                elements = versions.Select(version => version.Payload).OfType<IElement>().ToArray();
                var deleted = versions.Where(version => version.Payload == null).Select(version => version.Identity.Id).ToArray();

                try
                {
                    this.Assembler.Synchronize(elements, deleted);
                    return Result.Success;
                }
                catch (Exception exception)
                {
                    this.InvalidateModel();
                    this.appliedCommits.Clear();
                    return SessionErrors.Failed(exception);
                }
            }
            finally
            {
                Array.Clear(elements, 0, elements.Length);

                if (versions is List<DataVersion> ownedVersions)
                {
                    ownedVersions.Clear();
                }
            }
        }

        /// <summary>Loads a complete revision on the single reader and publishes it after synchronization.</summary>
        /// <param name="client">The captured native connection.</param>
        /// <param name="projectId">The project identity.</param>
        /// <param name="branch">The branch target, or null for a detached commit.</param>
        /// <param name="head">The commit to read, or null for an empty branch.</param>
        /// <param name="cancellationToken">The retrieval cancellation token.</param>
        /// <returns>The completion of loading the revision.</returns>
        private async Task LoadModelAsync(IPsmApiClient client, Guid projectId, SessionBranch branch, Guid? head, CancellationToken cancellationToken)
        {
            IReadOnlyList<IElement> elements = [];

            if (head is { } commitId)
            {
                var read = await this.ReadPagesAsync(token => client.GetElementsByProjectCommitAsync(projectId, commitId, cancellationToken: token),
                    (parameters, token) => client.GetElementsByProjectCommitAsync(projectId, commitId, queryParameters: parameters, cancellationToken: token), null, cancellationToken).ConfigureAwait(false);

                if (read.IsError)
                {
                    throw new ModelReadException(read.FirstError);
                }

                elements = read.Value;
            }

            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                var kept = elements.Select(element => element.Id).ToHashSet();

                try
                {
                    this.Assembler.Synchronize(elements, this.Assembler.Cache.Keys.Where(id => !kept.Contains(id)).ToArray());
                }
                catch
                {
                    this.InvalidateModel();
                    throw;
                }
            }
            finally
            {
                if (elements is List<IElement> ownedElements)
                {
                    ownedElements.Clear();
                }
            }

            this.PublishRevision(new ModelRevision(client, this.ServerAddress, projectId, branch, head));
            this.appliedCommits.Clear();

            if (head is { } loadedHead)
            {
                this.appliedCommits.Add(loadedHead);
            }
        }

        /// <summary>Atomically publishes the reader's last complete revision.</summary>
        /// <param name="revision">The completed revision, or null after closure.</param>
        private void PublishRevision(ModelRevision revision) => Volatile.Write(ref this.model, revision);

        /// <summary>Invalidates model metadata after partial assembly while retaining the connection.</summary>
        private void InvalidateModel()
        {
            var current = this.QueryModel();
            this.PublishRevision(current == null ? null : new ModelRevision(current.Client, current.ServerAddress));
            this.appliedCommits.Clear();
        }

        /// <summary>Reads the last immutable revision without blocking the processing loop.</summary>
        /// <returns>The last published revision, or null while disconnected.</returns>
        private ModelRevision QueryModel() => Volatile.Read(ref this.model);

        /// <summary>Requires an open native connection before a model request.</summary>
        /// <returns>The current client.</returns>
        /// <exception cref="InvalidOperationException">The session is closed.</exception>
        private IPsmApiClient QueryOpenModelClient() => this.IsOpen ? this.Client : throw new InvalidOperationException("No session connection is open.");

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

            /// <summary>Gets the project identity.</summary>
            public Guid? ProjectId { get; }

            /// <summary>Gets the branch target, or null for detached loading.</summary>
            public SessionBranch Branch { get; }

            /// <summary>Gets the commit represented by the graph, or null for an empty branch.</summary>
            public Guid? Head { get; }

            /// <summary>Creates a coherent revision snapshot without model payloads.</summary>
            /// <param name="client">The native connection.</param>
            /// <param name="serverAddress">The connection address.</param>
            /// <param name="projectId">The project identity, or null before loading.</param>
            /// <param name="branch">The stable branch target.</param>
            /// <param name="head">The model commit.</param>
            public ModelRevision(IPsmApiClient client, Uri serverAddress, Guid? projectId = null, SessionBranch branch = null, Guid? head = null)
            {
                this.Client = client;
                this.ServerAddress = serverAddress;
                this.ProjectId = projectId;
                this.Branch = branch;
                this.Head = head;
            }
        }

    }
}
