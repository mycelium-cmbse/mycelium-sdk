// ------------------------------------------------------------------------------------------------
//  <copyright file="ICommitService.cs" company="Starion Group S.A.">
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

    using SysML2.NET.PSM.DTO;

    /// <summary>
    /// Writes a change set as one commit through an open session, without applying it to the local model.
    /// </summary>
    public interface ICommitService
    {
        /// <summary>
        /// Submits one commit without modifying the caller's change set, including when submission fails.
        /// </summary>
        /// <remarks>
        /// Once submitted, the request uses the caller's token so session closure cannot discard a confirmed response.
        /// A lost response does not prove that the server rejected the write. Check the branch before retrying.
        /// </remarks>
        /// <param name="projectId">The project to commit to.</param>
        /// <param name="branchId">The branch to commit to.</param>
        /// <param name="changes">The pending changes; null, empty or unsupported sets are rejected without sending a request.</param>
        /// <param name="description">The description of the commit.</param>
        /// <param name="cancellationToken">The token that cancels submission.</param>
        /// <returns>The server's commit, or a session error describing the failure.</returns>
        Task<ErrorOr<Commit>> CommitAsync(Guid projectId, Guid branchId, ChangeSet changes, string description, CancellationToken cancellationToken = default);
    }
}
