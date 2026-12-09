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
        /// <summary>Serializes model loads and notification application across asynchronous requests.</summary>
        private readonly SemaphoreSlim modelOperations = new(1, 1);

        /// <summary>Protects synchronous model publication against connection closure.</summary>
        private readonly object modelGate = new();

        /// <summary>The commit identities already represented in the current loaded model.</summary>
        private readonly HashSet<Guid> appliedCommits = [];

        /// <summary>The single authoritative loaded revision and its connection.</summary>
        private ModelRevision model;

        /// <summary>Invalidates in-flight model retrieval when the connection closes.</summary>
        private long modelGeneration;

        /// <summary>Publishes only metadata, never DTO payloads, to subscriber-owned subscriptions.</summary>
        private event Action<ModelChangeNotification> modelChangeApplied;

        /// <summary>Gets the borrowed native assembler, shared by loading and notification application.</summary>
        public IAssembler Assembler => this.session.Assembler;

        /// <summary>Gets the native client of the current connection.</summary>
        public IPsmApiClient Client => this.session.Client;

        /// <summary>Gets the session-owned loaded branch, stable while its commits advance.</summary>
        public SessionBranch ActiveBranch
        {
            get
            {
                lock (this.modelGate)
                {
                    return this.QueryModel()?.Branch;
                }
            }
        }

        /// <summary>Gets the project and commit represented by the assembled graph.</summary>
        /// <remarks>The native connection's initial-load cache is not used as revision authority after delta application.</remarks>
        public (Guid ProjectId, Guid CommitId)? CurrentCommit
        {
            get
            {
                lock (this.modelGate)
                {
                    var current = this.QueryModel();
                    return current?.Head is { } head ? (current.ProjectId, head) : null;
                }
            }
        }

        /// <summary>Gets the commit represented by the graph, or null when unloaded or empty.</summary>
        public Guid? LocalHead => this.CurrentCommit?.CommitId;

        /// <summary>Gets changes published synchronously after graph and head advancement, with no scheduler or replay buffer.</summary>
        /// <remarks>Subscribers own subscription disposal and must not synchronously wait for another session operation.</remarks>
        public IObservable<ModelChangeNotification> Applied { get; }

        /// <summary>Loads a branch through the existing REST routes and establishes its authoritative session scope.</summary>
        /// <param name="projectId">The project identity.</param>
        /// <param name="branchId">The branch identity.</param>
        /// <param name="cancellationToken">The retrieval cancellation token.</param>
        /// <returns>The completion of loading, which ExecuteAsync maps to the existing session error surface.</returns>
        /// <exception cref="ArgumentException">A project or branch identity is empty.</exception>
        /// <exception cref="InvalidOperationException">The connection is closed or changes while loading.</exception>
        public async Task LoadBranchHead(Guid projectId, Guid branchId, CancellationToken cancellationToken)
        {
            ValidateIdentity(projectId, nameof(projectId));
            ValidateIdentity(branchId, nameof(branchId));
            await this.modelOperations.WaitAsync(cancellationToken).ConfigureAwait(false);

            try
            {
                var client = this.QueryOpenModelClient();
                var generation = this.modelGeneration;
                var branch = await client.GetBranchesByProjectAndIdAsync(projectId, branchId, cancellationToken).ConfigureAwait(false);
                await this.LoadModelAsync(client, generation, projectId, new SessionBranch(projectId, branchId), branch.Head, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                this.modelOperations.Release();
            }
        }

        /// <summary>Loads a detached commit without leaving a branch target active or relying on a stale native load cache.</summary>
        /// <param name="projectId">The project identity.</param>
        /// <param name="commitId">The commit identity.</param>
        /// <param name="cancellationToken">The retrieval cancellation token.</param>
        /// <returns>The completion of loading the commit.</returns>
        /// <exception cref="ArgumentException">A project or commit identity is empty.</exception>
        /// <exception cref="InvalidOperationException">The connection is closed or changes while loading.</exception>
        public async Task LoadCommit(Guid projectId, Guid commitId, CancellationToken cancellationToken)
        {
            ValidateIdentity(projectId, nameof(projectId));
            ValidateIdentity(commitId, nameof(commitId));
            await this.modelOperations.WaitAsync(cancellationToken).ConfigureAwait(false);

            try
            {
                var client = this.QueryOpenModelClient();
                await this.LoadModelAsync(client, this.modelGeneration, projectId, null, commitId, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                this.modelOperations.Release();
            }
        }

        /// <summary>Applies an in-order commit once through the existing changes route and shared assembler.</summary>
        /// <param name="notification">The commit metadata.</param>
        /// <param name="cancellationToken">The admission and retrieval cancellation token.</param>
        /// <returns>The disposition, or a request, scope or invalid-payload error.</returns>
        /// <exception cref="ArgumentNullException">The notification is null.</exception>
        public async Task<ErrorOr<ModelChangeApplication>> ApplyAsync(ModelChangeNotification notification, CancellationToken cancellationToken = default)
        {
            var change = notification ?? throw new ArgumentNullException(nameof(notification));
            var admission = await this.RequestAsync(async token =>
            {
                await this.modelOperations.WaitAsync(token).ConfigureAwait(false);
                return true;
            }, cancellationToken).ConfigureAwait(false);

            if (admission.IsError)
            {
                return admission.Errors;
            }

            try
            {
                ModelRevision current;

                lock (this.modelGate)
                {
                    if (!this.IsOpen)
                    {
                        return SessionErrors.NotOpen;
                    }

                    current = this.QueryModel();

                    if (current?.Branch == null || current.ProjectId != change.ProjectId || current.Branch.BranchId != change.BranchId)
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
                }

                var read = await this.ReadPagesAsync(token => current.Client.GetChangesByProjectCommitAsync(change.ProjectId, change.CommitId, cancellationToken: token),
                    (parameters, token) => current.Client.GetChangesByProjectCommitAsync(change.ProjectId, change.CommitId, parameters, token), null, cancellationToken).ConfigureAwait(false);

                if (read.IsError)
                {
                    return read.Errors;
                }

                try
                {
                    lock (this.modelGate)
                    {
                        if (!ReferenceEquals(current, this.QueryModel()))
                        {
                            return Error.Conflict("Model.Changed", "The loaded model changed while the delta was retrieved.");
                        }

                        if (cancellationToken.IsCancellationRequested)
                        {
                            return SessionErrors.Cancelled(new OperationCanceledException(cancellationToken));
                        }

                        var applied = this.SynchronizeChange(read.Value);

                        if (applied.IsError)
                        {
                            return applied.Errors;
                        }

                        this.model = new ModelRevision(current.Client, current.ProjectId, current.Branch, change.CommitId);
                        this.appliedCommits.Add(change.CommitId);
                        this.modelChangeApplied?.Invoke(change);
                        return ModelChangeApplication.Applied;
                    }
                }
                finally
                {
                    if (read.Value is List<DataVersion> ownedVersions)
                    {
                        ownedVersions.Clear();
                    }

                }
            }
            finally
            {
                this.modelOperations.Release();
            }
        }

        /// <summary>Qualifies each subscriber's delivery against reentrant session closure or replacement.</summary>
        /// <param name="notification">The metadata of the already applied commit.</param>
        /// <returns>Whether the subscriber can still read the model represented by the notification.</returns>
        private bool IsAppliedModelCurrent(ModelChangeNotification notification)
        {
            lock (this.modelGate)
            {
                var current = this.QueryModel();
                return current?.Head == notification.CommitId && current.ProjectId == notification.ProjectId && current.Branch?.BranchId == notification.BranchId;
            }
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
                    this.model = null;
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

        /// <summary>Reads a complete revision and replaces the graph only if its original connection is still current.</summary>
        /// <param name="client">The captured native connection.</param>
        /// <param name="generation">The captured connection generation.</param>
        /// <param name="projectId">The project identity.</param>
        /// <param name="branch">The branch target, or null for a detached commit.</param>
        /// <param name="head">The commit to read, or null for an empty branch.</param>
        /// <param name="cancellationToken">The retrieval cancellation token.</param>
        /// <returns>The completion of loading the revision.</returns>
        private async Task LoadModelAsync(IPsmApiClient client, long generation, Guid projectId, SessionBranch branch, Guid? head, CancellationToken cancellationToken)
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

            lock (this.modelGate)
            {
                if (generation != this.modelGeneration || !ReferenceEquals(client, this.Client))
                {
                    throw new InvalidOperationException("The session connection changed while the model was read.");
                }

                cancellationToken.ThrowIfCancellationRequested();
                var kept = elements.Select(element => element.Id).ToHashSet();

                try
                {
                    this.Assembler.Synchronize(elements, this.Assembler.Cache.Keys.Where(id => !kept.Contains(id)).ToArray());
                }
                catch
                {
                    this.model = null;
                    this.appliedCommits.Clear();
                    throw;
                }
                finally
                {
                    if (elements is List<IElement> ownedElements)
                    {
                        ownedElements.Clear();
                    }
                }

                this.model = new ModelRevision(client, projectId, branch, head);
                this.appliedCommits.Clear();

                if (head is { } loadedHead)
                {
                    this.appliedCommits.Add(loadedHead);
                }
            }
        }

        /// <summary>Queries the loaded revision only while its connection identity remains current.</summary>
        /// <returns>The current revision or null after disconnection or native reconnection.</returns>
        private ModelRevision QueryModel() => this.model != null && ReferenceEquals(this.model.Client, this.Client) ? this.model : null;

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

            /// <summary>Gets the project identity.</summary>
            public Guid ProjectId { get; }

            /// <summary>Gets the branch target, or null for detached loading.</summary>
            public SessionBranch Branch { get; }

            /// <summary>Gets the commit represented by the graph, or null for an empty branch.</summary>
            public Guid? Head { get; }

            /// <summary>Creates a coherent revision snapshot without model payloads.</summary>
            /// <param name="client">The native connection.</param>
            /// <param name="projectId">The project identity.</param>
            /// <param name="branch">The stable branch target.</param>
            /// <param name="head">The model commit.</param>
            public ModelRevision(IPsmApiClient client, Guid projectId, SessionBranch branch, Guid? head)
            {
                this.Client = client;
                this.ProjectId = projectId;
                this.Branch = branch;
                this.Head = head;
            }
        }

    }
}
