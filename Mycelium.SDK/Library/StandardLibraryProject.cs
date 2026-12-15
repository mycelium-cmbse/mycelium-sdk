// ------------------------------------------------------------------------------------------------
//  <copyright file="StandardLibraryProject.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.Library
{
    using System;
    using System.Diagnostics.CodeAnalysis;

    /// <summary>
    /// A SysML v2 standard library provisioned as a read-only project, which a user project uses through a <c>ProjectUsage</c>.
    /// </summary>
    public sealed class StandardLibraryProject
    {
        /// <summary>
        /// The URL that, followed by the library name, names the project in the RFC 4122 URL name space.
        /// </summary>
        [SuppressMessage("Major Code Smell", "S1075:URIs should not be hardcoded",
            Justification = "The URL is a name that seeds the project id, never a location that is read.")]
        private const string ProjectUrlPrefix = "https://github.com/mycelium-cmbse/library/";

        /// <summary>
        /// The name of the default branch of every library project.
        /// </summary>
        private const string DefaultBranchName = "main";

        /// <summary>
        /// The prefix that, followed by the release, names the tag of a release.
        /// </summary>
        private const string TagNamePrefix = "tag/";

        /// <summary>
        /// Initializes a new instance of the <see cref="StandardLibraryProject"/> class.
        /// </summary>
        /// <param name="name">The name of the library.</param>
        /// <param name="isMandatory">A value indicating whether every user project must use the library.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is <see langword="null"/>, empty or white space.</exception>
        public StandardLibraryProject(string name, bool isMandatory)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A library must be named.", nameof(name));
            }

            this.Name = name;
            this.IsMandatory = isMandatory;
            this.Id = Guid.UrlNamespace.CreateNameBasedUuid(ProjectUrlPrefix + name);
            this.DefaultBranchId = this.Id.CreateNameBasedUuid(DefaultBranchName);
        }

        /// <summary>
        /// Gets the name of the library.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Gets the identifier of the project.
        /// </summary>
        public Guid Id { get; }

        /// <summary>
        /// Gets a value indicating whether every user project must use the library.
        /// </summary>
        public bool IsMandatory { get; }

        /// <summary>
        /// Gets the identifier of the default branch of the project.
        /// </summary>
        public Guid DefaultBranchId { get; }

        /// <summary>
        /// Gives the identifier of the commit of a release, which a <c>ProjectUsage</c> names as its <c>usedProjectCommit</c>.
        /// </summary>
        /// <param name="release">The release tag of the OMG <c>SysML-v2-Release</c> repository that the library comes from.</param>
        /// <returns>The identifier of the commit of <paramref name="release"/>.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="release"/> is <see langword="null"/>, empty or white space.</exception>
        public Guid QueryCommitId(string release)
        {
            return this.Id.CreateNameBasedUuid(ValidateRelease(release));
        }

        /// <summary>
        /// Gives the identifier of the tag of a release.
        /// </summary>
        /// <param name="release">The release tag of the OMG <c>SysML-v2-Release</c> repository that the library comes from.</param>
        /// <returns>The identifier of the tag of <paramref name="release"/>.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="release"/> is <see langword="null"/>, empty or white space.</exception>
        public Guid QueryTagId(string release)
        {
            return this.Id.CreateNameBasedUuid(TagNamePrefix + ValidateRelease(release));
        }

        /// <summary>
        /// Returns the release when it names one.
        /// </summary>
        /// <param name="release">The release tag.</param>
        /// <returns><paramref name="release"/>, unchanged.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="release"/> is <see langword="null"/>, empty or white space.</exception>
        private static string ValidateRelease(string release)
        {
            return string.IsNullOrWhiteSpace(release) ? throw new ArgumentException("A release must be named.", nameof(release)) : release;
        }
    }
}
