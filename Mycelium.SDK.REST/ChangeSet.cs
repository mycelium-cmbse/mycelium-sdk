// ------------------------------------------------------------------------------------------------
//  <copyright file="ChangeSet.cs" company="Starion Group S.A.">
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

    using SysML2.NET.Common;
    using SysML2.NET.PSM.DTO;

    /// <summary>
    /// Collects pending puts and deletions, with at most one change per data identity.
    /// </summary>
    /// <remarks>
    /// The caller owns the set and its payloads; it is not thread-safe. Use a new set after a successful commit.
    /// </remarks>
    public sealed class ChangeSet
    {
        /// <summary>
        /// The identities that already existed when the edit began.
        /// </summary>
        private readonly HashSet<Guid> existingIds;

        /// <summary>
        /// The identities first introduced by this set, retained even after cancelling their pending creations.
        /// </summary>
        private readonly HashSet<Guid> newIds = [];

        /// <summary>
        /// The pending payload per identity, with null representing deletion.
        /// </summary>
        private readonly Dictionary<Guid, IData> changes = [];

        /// <summary>
        /// Gets the number of pending changes.
        /// </summary>
        public int Count => this.changes.Count;

        /// <summary>
        /// Gets a value indicating whether there are no pending changes.
        /// </summary>
        public bool IsEmpty => this.changes.Count == 0;

        /// <summary>
        /// Initializes a set for an edit in which all put identities are new.
        /// </summary>
        public ChangeSet() : this([])
        {
        }

        /// <summary>
        /// Initializes a set with a snapshot of the pre-existing identities relevant to the edit.
        /// </summary>
        /// <param name="existingIds">All identities that may be put during this edit and already exist in its base commit.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="existingIds" /> is null.</exception>
        public ChangeSet(IEnumerable<Guid> existingIds)
        {
            var identities = existingIds ?? throw new ArgumentNullException(nameof(existingIds));
            this.existingIds = [.. identities];
        }

        /// <summary>
        /// Records a creation or update, replacing any pending change for the same identity.
        /// </summary>
        /// <param name="data">A payload supported by the SDK request mapper, whose identity is captured when it is put.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="data" /> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the identity of <paramref name="data" /> is empty.</exception>
        public void Put(IData data)
        {
            var payload = data ?? throw new ArgumentNullException(nameof(data));
            var id = payload.Id;

            if (id == Guid.Empty)
            {
                throw new ArgumentException("The data must have a non-empty identity.", nameof(data));
            }

            if (!this.existingIds.Contains(id))
            {
                this.newIds.Add(id);
            }

            this.changes[id] = payload;
        }

        /// <summary>
        /// Records a deletion, or removes a pending creation of data absent from the base commit.
        /// </summary>
        /// <param name="id">The identity to delete.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="id" /> is empty.</exception>
        public void Delete(Guid id)
        {
            if (id == Guid.Empty)
            {
                throw new ArgumentException("The identity must not be empty.", nameof(id));
            }

            if (this.newIds.Contains(id))
            {
                this.changes.Remove(id);
                return;
            }

            this.changes[id] = null;
        }

        /// <summary>
        /// Creates request entries without modifying the pending changes or their payloads.
        /// </summary>
        /// <returns>One request entry per identity, with null payloads for deletions.</returns>
        /// <exception cref="NotSupportedException">Thrown when a payload has no supported request representation.</exception>
        internal List<DataVersionRequest> ToRequest()
        {
            return [.. this.changes.Select(change => new DataVersionRequest { Identity = new DataIdentityRequest { Id = change.Key }, Payload = DataMapper.ToRequest(change.Value) })];
        }
    }
}
