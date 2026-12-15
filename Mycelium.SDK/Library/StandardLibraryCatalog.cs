// ------------------------------------------------------------------------------------------------
//  <copyright file="StandardLibraryCatalog.cs" company="Starion Group S.A.">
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
    using System.Linq;

    /// <summary>
    /// The catalog of the SysML v2 standard library projects that Fabric provisions; it is immutable, so a host registers it as a singleton.
    /// </summary>
    public sealed class StandardLibraryCatalog : IStandardLibraryCatalog
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="StandardLibraryCatalog"/> class.
        /// </summary>
        public StandardLibraryCatalog()
        {
            this.Projects =
            [
                new StandardLibraryProject(StandardLibraryNames.KernelLibraries, isMandatory: true),
                new StandardLibraryProject(StandardLibraryNames.SystemsLibrary, isMandatory: true),
                new StandardLibraryProject(StandardLibraryNames.QuantitiesAndUnits, isMandatory: false),
                new StandardLibraryProject(StandardLibraryNames.Analysis, isMandatory: false),
                new StandardLibraryProject(StandardLibraryNames.CauseAndEffect, isMandatory: false),
                new StandardLibraryProject(StandardLibraryNames.Geometry, isMandatory: false),
                new StandardLibraryProject(StandardLibraryNames.Metadata, isMandatory: false),
                new StandardLibraryProject(StandardLibraryNames.RequirementDerivation, isMandatory: false)
            ];

            this.ProjectsByName = this.Projects.ToDictionary(project => project.Name, StringComparer.Ordinal);
            this.MandatoryProjects = [.. this.Projects.Where(project => project.IsMandatory)];
            this.OptionalProjects = [.. this.Projects.Where(project => !project.IsMandatory)];
        }

        /// <summary>
        /// Gets every standard library project, the mandatory ones first.
        /// </summary>
        public IReadOnlyList<StandardLibraryProject> Projects { get; }

        /// <summary>
        /// Gets the projects by their names, compared ordinally.
        /// </summary>
        private Dictionary<string, StandardLibraryProject> ProjectsByName { get; }

        /// <summary>
        /// Gets the projects that every user project must use.
        /// </summary>
        private IReadOnlyCollection<StandardLibraryProject> MandatoryProjects { get; }

        /// <summary>
        /// Gets the projects that a user project may use.
        /// </summary>
        private IReadOnlyCollection<StandardLibraryProject> OptionalProjects { get; }

        /// <summary>
        /// Gets the standard library projects that every user project must use, or those it may use.
        /// </summary>
        /// <param name="isMandatory"><see langword="true"/> for the mandatory projects; <see langword="false"/> for the optional ones.</param>
        /// <returns>The projects whose <see cref="StandardLibraryProject.IsMandatory"/> equals <paramref name="isMandatory"/>, in the order of <see cref="Projects"/>.</returns>
        public IReadOnlyCollection<StandardLibraryProject> GetProjects(bool isMandatory)
        {
            return isMandatory ? this.MandatoryProjects : this.OptionalProjects;
        }

        /// <summary>
        /// Gets the standard library project of a name.
        /// </summary>
        /// <param name="name">The name of the library, one of the <see cref="StandardLibraryNames"/>.</param>
        /// <returns>The project named <paramref name="name"/>.</returns>
        /// <exception cref="ArgumentException">Thrown when no standard library project is named <paramref name="name"/>.</exception>
        public StandardLibraryProject GetProject(string name)
        {
            return name != null && this.ProjectsByName.TryGetValue(name, out var project)
                ? project
                : throw new ArgumentException($"No standard library project is named '{name}'.", nameof(name));
        }
    }
}
