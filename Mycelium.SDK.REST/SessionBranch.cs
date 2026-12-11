// ------------------------------------------------------------------------------------------------
//  <copyright file="SessionBranch.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.REST
{
    using System;

    /// <summary>Identifies a loaded branch on the current session connection.</summary>
    /// <remarks>The session retains the same instance while commits advance within that branch.</remarks>
    public sealed class SessionBranch
    {
        /// <summary>Gets the server project identity.</summary>
        public Guid ProjectId { get; }

        /// <summary>Gets the branch identity within the project.</summary>
        public Guid BranchId { get; }

        /// <summary>Creates a branch target for a model loaded by the session.</summary>
        /// <param name="projectId">The project identity.</param>
        /// <param name="branchId">The branch identity.</param>
        internal SessionBranch(Guid projectId, Guid branchId)
        {
            this.ProjectId = projectId;
            this.BranchId = branchId;
        }
    }
}
