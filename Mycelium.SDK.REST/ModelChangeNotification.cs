// ------------------------------------------------------------------------------------------------
//  <copyright file="ModelChangeNotification.cs" company="Starion Group S.A.">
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

    /// <summary>Identifies a committed model change without retaining its data-transfer payloads.</summary>
    public sealed class ModelChangeNotification
    {
        /// <summary>Gets the project whose model changed.</summary>
        public Guid ProjectId { get; }

        /// <summary>Gets the branch on which the commit was announced.</summary>
        public Guid BranchId { get; }

        /// <summary>Gets the immutable commit identity used for deduplication.</summary>
        public Guid CommitId { get; }

        /// <summary>Gets the commit parents supplied by the transport.</summary>
        public IReadOnlyList<Guid> Parents { get; }

        /// <summary>Creates a notification with an owned, read-only copy of its parent identities.</summary>
        /// <param name="projectId">The project identity.</param>
        /// <param name="branchId">The branch identity.</param>
        /// <param name="commitId">The commit identity.</param>
        /// <param name="parents">The parent identities, empty for an initial commit.</param>
        /// <exception cref="ArgumentNullException">The parent sequence is null.</exception>
        /// <exception cref="ArgumentException">An identity is empty.</exception>
        public ModelChangeNotification(Guid projectId, Guid branchId, Guid commitId, IEnumerable<Guid> parents)
        {
            if (projectId == Guid.Empty)
            {
                throw new ArgumentException("A project identity is required.", nameof(projectId));
            }

            if (branchId == Guid.Empty)
            {
                throw new ArgumentException("A branch identity is required.", nameof(branchId));
            }

            if (commitId == Guid.Empty)
            {
                throw new ArgumentException("A commit identity is required.", nameof(commitId));
            }

            var parentIds = (parents ?? throw new ArgumentNullException(nameof(parents))).ToArray();

            if (parentIds.Contains(Guid.Empty))
            {
                throw new ArgumentException("Parent identities must be nonempty.", nameof(parents));
            }

            this.ProjectId = projectId;
            this.BranchId = branchId;
            this.CommitId = commitId;
            this.Parents = Array.AsReadOnly(parentIds);
        }
    }
}
