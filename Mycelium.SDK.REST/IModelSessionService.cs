// ------------------------------------------------------------------------------------------------
//  <copyright file="IModelSessionService.cs" company="Starion Group S.A.">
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

    using ErrorOr;

    using SySML2.NET.REST;

    /// <summary>Adds a serialized view of the native model revision to the session without changing the shipped connection interface.</summary>
    /// <remarks>
    /// The notifier borrows this session; the session owns the native model and serializes its mutations.
    /// Native context operations can throw; use ExecuteAsync for ErrorOr results.
    /// </remarks>
    public interface IModelSessionService : ISessionService, ISessionContext
    {
        /// <summary>Gets the loaded branch target, or null when no branch model is loaded.</summary>
        /// <remarks>The target retains its identity while the local head advances.</remarks>
        SessionBranch ActiveBranch { get; }

        /// <summary>Applies a commit only on the specified loaded branch, in session order.</summary>
        /// <param name="projectId">The project identifier.</param>
        /// <param name="branchId">The branch the commit belongs to.</param>
        /// <param name="commitId">The commit identifier.</param>
        /// <param name="parents">The parent identifiers, empty for an initial commit.</param>
        /// <param name="onApplied">Called synchronously after revision publication and before the next mutation. Do not block on queued work.</param>
        /// <param name="cancellationToken">The caller's cancellation token.</param>
        /// <returns>The native disposition or a session, scope or delta error.</returns>
        /// <exception cref="ArgumentNullException">The parent collection or callback is null.</exception>
        Task<ErrorOr<CommitApplication>> ApplyBranchCommitAsync(Guid projectId, Guid branchId, Guid commitId, IReadOnlyList<Guid> parents,
            Action onApplied, CancellationToken cancellationToken);

        /// <summary>Retires the connection immediately and returns the completion of serialized native closure.</summary>
        /// <param name="cancellationToken">The token checked before closure starts.</param>
        /// <returns>Success after closure, or a session error.</returns>
        Task<ErrorOr<Success>> CloseAsync(CancellationToken cancellationToken = default);
    }
}
