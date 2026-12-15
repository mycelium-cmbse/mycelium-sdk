// ------------------------------------------------------------------------------------------------
//  <copyright file="StandardLibraryNames.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.Library
{
    /// <summary>
    /// The names of the SysML v2 standard library projects; a name seeds the project id, so it never changes once released.
    /// </summary>
    public static class StandardLibraryNames
    {
        /// <summary>
        /// The Kernel Semantic, Data Type and Function libraries, one project because they reference each other.
        /// </summary>
        public const string KernelLibraries = "Kernel Libraries";

        /// <summary>
        /// The Systems Library.
        /// </summary>
        public const string SystemsLibrary = "Systems Library";

        /// <summary>
        /// The Quantities and Units library.
        /// </summary>
        public const string QuantitiesAndUnits = "Quantities and Units";

        /// <summary>
        /// The Analysis library.
        /// </summary>
        public const string Analysis = "Analysis";

        /// <summary>
        /// The Cause and Effect library.
        /// </summary>
        public const string CauseAndEffect = "Cause and Effect";

        /// <summary>
        /// The Geometry library.
        /// </summary>
        public const string Geometry = "Geometry";

        /// <summary>
        /// The Metadata library.
        /// </summary>
        public const string Metadata = "Metadata";

        /// <summary>
        /// The Requirement Derivation library.
        /// </summary>
        public const string RequirementDerivation = "Requirement Derivation";
    }
}
