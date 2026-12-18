// ------------------------------------------------------------------------------------------------
//  <copyright file="ModelChangeApplication.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.REST
{
    /// <summary>
    /// Describes whether the announced commit changed the local model.
    /// </summary>
    public enum ModelChangeApplication
    {
        /// <summary>
        /// The graph and local head advanced before publication on Applied.
        /// </summary>
        Applied,

        /// <summary>
        /// The commit was already represented in this loaded model.
        /// </summary>
        AlreadyApplied,

        /// <summary>
        /// The parent chain is missing; the caller must arrange ordered catch-up without applying this delta.
        /// </summary>
        CatchUpRequired
    }
}
