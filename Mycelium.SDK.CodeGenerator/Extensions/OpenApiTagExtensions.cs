// ------------------------------------------------------------------------------------------------
//  <copyright file="OpenApiTagExtensions.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.CodeGenerator.Extensions
{
    using Humanizer;

    /// <summary>
    /// Provides Mycelium-specific queries for OpenAPI tags.
    /// </summary>
    public static class OpenApiTagExtensions
    {
        /// <summary>
        /// The suffix appended to every generated Carter module name.
        /// </summary>
        private const string ModuleNameSuffix = "Api";

        /// <summary>
        /// The prefix of every generated operations interface name.
        /// </summary>
        private const string OperationsInterfaceNamePrefix = "I";

        /// <summary>
        /// The suffix appended to every generated operations interface name.
        /// </summary>
        private const string OperationsInterfaceNameSuffix = "Operations";

        /// <param name="tag">
        /// The OpenAPI tag name that is queried.
        /// </param>
        extension(string tag)
        {
            /// <summary>
            /// Queries the type name of the Carter module that carries the routes of an OpenAPI tag.
            /// </summary>
            /// <returns>
            /// The type name of the Carter module - for example <c>DiffMergeApi</c> for the
            /// <c>Diff &amp; Merge</c> tag.
            /// </returns>
            /// <remarks>
            /// The name is derived rather than looked up in a table, so a tag added or renamed by a
            /// future specification export needs no change here. Characters that cannot appear in a C#
            /// identifier are replaced by a space, <see cref="InflectorExtensions.Pascalize" /> then
            /// removes the whitespace and capitalizes each word, and
            /// <see cref="ReservedCSharpNameMapper.Map" /> remains the final gate on the result.
            /// </remarks>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the tag is <see langword="null" />.
            /// </exception>
            /// <exception cref="ArgumentException">
            /// Thrown when the tag is empty, or when the derived name cannot be represented as a legal
            /// C# identifier.
            /// </exception>
            public string QueryModuleName()
            {
                ArgumentException.ThrowIfNullOrEmpty(tag);

                return ReservedCSharpNameMapper.Map($"{QueryIdentifierStem(tag)}{ModuleNameSuffix}");
            }

            /// <summary>
            /// Queries the type name of the interface that declares the operations of an OpenAPI tag, which
            /// the generated handlers of its Carter module call and a hand-written class implements.
            /// </summary>
            /// <returns>
            /// The type name of the operations interface - for example <c>IOrganizationsOperations</c> for
            /// the <c>Organizations</c> tag, whose Carter module is <c>OrganizationsApi</c>.
            /// </returns>
            /// <remarks>
            /// The name is built from the same identifier as <see cref="QueryModuleName" />, so a module and
            /// its operations interface always name the same tag.
            /// </remarks>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the tag is <see langword="null" />.
            /// </exception>
            /// <exception cref="ArgumentException">
            /// Thrown when the tag is empty, or when the derived name cannot be represented as a legal
            /// C# identifier.
            /// </exception>
            public string QueryOperationsInterfaceName()
            {
                ArgumentException.ThrowIfNullOrEmpty(tag);

                return ReservedCSharpNameMapper.Map($"{OperationsInterfaceNamePrefix}{QueryIdentifierStem(tag)}{OperationsInterfaceNameSuffix}");
            }
        }

        /// <summary>
        /// Queries the identifier that the names generated for an OpenAPI tag are built from.
        /// </summary>
        /// <param name="tag">
        /// The OpenAPI tag name that is queried.
        /// </param>
        /// <returns>
        /// The Pascal-cased tag - for example <c>DiffMerge</c> for the <c>Diff &amp; Merge</c> tag.
        /// </returns>
        private static string QueryIdentifierStem(string tag)
        {
            var identifierCharacters = tag
                .Select(character => char.IsLetterOrDigit(character) ? character : ' ')
                .ToArray();

            return new string(identifierCharacters).Pascalize();
        }
    }
}
