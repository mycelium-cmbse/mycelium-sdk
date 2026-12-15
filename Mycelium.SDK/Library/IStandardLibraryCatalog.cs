// ------------------------------------------------------------------------------------------------
//  <copyright file="IStandardLibraryCatalog.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.Library
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Identifies the SysML v2 standard library projects, so that a client names a library project and the commit of a release without querying the server.
    /// </summary>
    public interface IStandardLibraryCatalog
    {
        /// <summary>
        /// Gets every standard library project, the mandatory ones first.
        /// </summary>
        IReadOnlyList<StandardLibraryProject> Projects { get; }

        /// <summary>
        /// Gets the standard library projects that every user project must use, or those it may use.
        /// </summary>
        /// <param name="isMandatory"><see langword="true"/> for the mandatory projects; <see langword="false"/> for the optional ones.</param>
        /// <returns>The projects whose <see cref="StandardLibraryProject.IsMandatory"/> equals <paramref name="isMandatory"/>, in the order of <see cref="Projects"/>.</returns>
        IReadOnlyCollection<StandardLibraryProject> GetProjects(bool isMandatory);

        /// <summary>
        /// Gets the standard library project of a name.
        /// </summary>
        /// <param name="name">The name of the library, one of the <see cref="StandardLibraryNames"/>.</param>
        /// <returns>The project named <paramref name="name"/>.</returns>
        /// <exception cref="ArgumentException">Thrown when no standard library project is named <paramref name="name"/>.</exception>
        StandardLibraryProject GetProject(string name);
    }
}
