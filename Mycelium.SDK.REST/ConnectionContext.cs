// ------------------------------------------------------------------------------------------------
//  <copyright file="ConnectionContext.cs" company="Starion Group S.A.">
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

    using Mycelium.SDK.Library;

    using SysML2.NET.Dal;

    using SySML2.NET.REST;

    /// <summary>
    /// Pins a client to its opening. Read callbacks enqueue mutations; reader callbacks run them in place.
    /// </summary>
    internal sealed class ConnectionContext : ISessionContext
    {
        /// <summary>
        /// The publisher of the connection and model revision.
        /// </summary>
        private readonly SessionService owner;

        /// <summary>
        /// The native session, accessed for mutations only on the reader.
        /// </summary>
        private readonly ISession session;

        /// <summary>
        /// The reader's linked cancellation token, absent on page and command contexts.
        /// </summary>
        private readonly CancellationToken? readerToken;

        /// <summary>
        /// Direct calls must not overlap or outlive the queue item, even if a callback forgets to await one.
        /// </summary>
        private TaskCompletionSource<bool> active;

        /// <summary>
        /// Prevents an escaped reader context from running another mutation.
        /// </summary>
        private volatile bool expired;

        /// <summary>
        /// Creates a context pinned to the original client.
        /// </summary>
        /// <param name="owner">The owning session.</param>
        /// <param name="session">The native model owner.</param>
        /// <param name="lifetime">The connection token.</param>
        /// <param name="readerToken">The token of the owning reader operation, if any.</param>
        internal ConnectionContext(SessionService owner, ISession session, CancellationToken lifetime, CancellationToken? readerToken = null)
        {
            this.owner = owner;
            this.session = session;
            this.Lifetime = lifetime;
            this.Client = session.Client;
            this.readerToken = readerToken;
        }

        /// <summary>
        /// Gets the cancellation token for this opening.
        /// </summary>
        internal CancellationToken Lifetime { get; }

        /// <summary>
        /// Gets the original client, never its replacement.
        /// </summary>
        public IPsmApiClient Client { get; }

        /// <summary>
        /// Gets the assembler while the connection owns it.
        /// </summary>
        /// <exception cref="InvalidOperationException">The context has been retired.</exception>
        public IAssembler Assembler => this.Revision != null ? this.session.Assembler : throw new InvalidOperationException("The session is closed.");

        /// <summary>
        /// Gets the currently published branch on this connection.
        /// </summary>
        public (Guid ProjectId, Guid BranchId)? CurrentBranch => this.Revision?.Branch;

        /// <summary>
        /// Gets the currently published commit on this connection.
        /// </summary>
        public (Guid ProjectId, Guid CommitId)? CurrentCommit => this.Revision?.Commit;

        /// <summary>
        /// Gets the last publication belonging to this opening only.
        /// </summary>
        private SessionState Revision => !this.expired && this.owner.State is { Context: not null } current && current.Lifetime == this.Lifetime ? current : null;

        /// <summary>
        /// Runs branch loading after previously admitted model operations.
        /// </summary>
        /// <param name="projectId">The project identity.</param>
        /// <param name="branchId">The branch identity.</param>
        /// <param name="cancellationToken">The caller's token.</param>
        /// <returns>The completion of loading, which ExecuteAsync maps to the existing session error surface.</returns>
        /// <exception cref="ArgumentException">A project or branch identity is empty.</exception>
        /// <exception cref="InvalidOperationException">The session is closed, a page repeats or assembly fails and invalidates the revision.</exception>
        /// <exception cref="OperationCanceledException">The connection is retired or loading is cancelled.</exception>
        public Task LoadBranchHead(Guid projectId, Guid branchId, CancellationToken cancellationToken)
        {
            projectId.ThrowIfEmpty(nameof(projectId));
            branchId.ThrowIfEmpty(nameof(branchId));
            return this.LoadAsync(token => this.session.LoadBranchHead(projectId, branchId, token), cancellationToken);
        }

        /// <summary>
        /// Runs detached loading and clears the branch target on successful completion.
        /// </summary>
        /// <param name="projectId">The project identity.</param>
        /// <param name="commitId">The commit identity.</param>
        /// <param name="cancellationToken">The caller's token.</param>
        /// <returns>The completion of loading the commit.</returns>
        /// <exception cref="ArgumentException">A project or commit identity is empty.</exception>
        /// <exception cref="InvalidOperationException">The session is closed, a page repeats or assembly fails and invalidates the revision.</exception>
        /// <exception cref="OperationCanceledException">The connection is retired or loading is cancelled.</exception>
        public Task LoadCommit(Guid projectId, Guid commitId, CancellationToken cancellationToken)
        {
            projectId.ThrowIfEmpty(nameof(projectId));
            commitId.ThrowIfEmpty(nameof(commitId));
            return this.LoadAsync(token => this.session.LoadCommit(projectId, commitId, token), cancellationToken);
        }

        /// <summary>
        /// Runs a native commit application and publishes its revision without synthesizing a transport notification.
        /// </summary>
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
            var parentIds = (parents ?? throw new ArgumentNullException(nameof(parents))).ToArray();
            return this.RunAsync(token => this.session.ApplyCommit(projectId, branchId, commitId, parentIds, token), cancellationToken);
        }

        /// <summary>
        /// Restricts direct native calls to the duration of a queued callback.
        /// </summary>
        /// <typeparam name="T">The callback result.</typeparam>
        /// <param name="mutation">The mutation to run.</param>
        /// <param name="token">The linked operation token.</param>
        /// <returns>The mutation result.</returns>
        internal async Task<ErrorOr<T>> OnReaderAsync<T>(Func<ISessionContext, CancellationToken, Task<ErrorOr<T>>> mutation, CancellationToken token)
        {
            var context = new ConnectionContext(this.owner, this.session, this.Lifetime, token);
            try
            {
                return await mutation(context, token).ConfigureAwait(false);
            }
            finally
            {
                context.expired = true;
                var pending = Interlocked.Exchange(ref context.active, null);
                if (pending != null)
                {
                    await pending.Task.ConfigureAwait(false);
                }
            }
        }

        /// <summary>
        /// Adapts a native load to the common mutation path.
        /// </summary>
        /// <param name="load">The branch or commit load.</param>
        /// <param name="caller">The caller token.</param>
        /// <returns>The completion of loading.</returns>
        private Task<Success> LoadAsync(Func<CancellationToken, Task> load, CancellationToken caller)
        {
            return this.RunAsync(async token =>
            {
                await load(token).ConfigureAwait(false);
                return Result.Success;
            }, caller);
        }

        /// <summary>
        /// Executes directly only within the queued callback, never waiting on the same reader.
        /// </summary>
        /// <typeparam name="T">The native result type.</typeparam>
        /// <param name="operation">The native operation.</param>
        /// <param name="caller">The caller token.</param>
        /// <returns>The native result after publication.</returns>
        private Task<T> RunAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken caller)
        {
            async Task<T> ExecuteAsync(CancellationToken token)
            {
                token.ThrowIfCancellationRequested();
                var current = this.Revision ?? throw new OperationCanceledException(this.Lifetime);
                T result;

                try
                {
                    result = await operation(token).ConfigureAwait(false);
                }
                finally
                {
                    this.owner.Publish(current);
                }

                if (this.owner.State.Lifetime != this.Lifetime)
                {
                    throw new OperationCanceledException(this.Lifetime);
                }

                return result;
            }

            return this.readerToken is { } reader
                ? this.RunDirectAsync(ExecuteAsync, reader, caller)
                : this.owner.EnqueueAsync(ExecuteAsync, this.Lifetime, caller);
        }

        /// <summary>
        /// Rejects parallel calls and keeps the reader until the native operation finishes.
        /// </summary>
        /// <typeparam name="T">The native result type.</typeparam>
        /// <param name="execute">The native call including publication.</param>
        /// <param name="reader">The reader lifetime and original caller's cancellation.</param>
        /// <param name="caller">The token passed to this specific operation.</param>
        /// <returns>The published result.</returns>
        /// <exception cref="InvalidOperationException">Another direct operation is in progress.</exception>
        /// <exception cref="OperationCanceledException">The operation was cancelled or its context retired.</exception>
        private async Task<T> RunDirectAsync<T>(Func<CancellationToken, Task<T>> execute, CancellationToken reader, CancellationToken caller)
        {
            var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            if (Interlocked.CompareExchange(ref this.active, completion, null) != null)
            {
                throw new InvalidOperationException("Await the previous model mutation before starting another.");
            }

            try
            {
                if (reader == caller || !caller.CanBeCanceled)
                {
                    return await execute(reader).ConfigureAwait(false);
                }

                using var linked = CancellationTokenSource.CreateLinkedTokenSource(reader, caller);
                return await execute(linked.Token).ConfigureAwait(false);
            }
            finally
            {
                Interlocked.Exchange(ref this.active, null);
                completion.SetResult(true);
            }
        }
    }
}
