// ------------------------------------------------------------------------------------------------
//  <copyright file="OpenApiParameterExtensions.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.CodeGenerator.Extensions
{
    using System.Text.Json;

    using Humanizer;

    using Microsoft.OpenApi;

    /// <summary>
    /// Provides Mycelium-specific queries for the OpenAPI parameters of a client operation or of a Carter
    /// handler.
    /// </summary>
    public static class OpenApiParameterExtensions
    {
        /// <summary>
        /// The suffix that names the identifier of a resource.
        /// </summary>
        private const string IdentifierSuffix = "Id";

        /// <param name="parameter">
        /// The OpenAPI parameter that is queried.
        /// </param>
        extension(IOpenApiParameter parameter)
        {
            /// <summary>
            /// Queries the C# identifier of a parameter.
            /// </summary>
            /// <returns>
            /// The parameter name, escaped when it is a reserved C# keyword.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the parameter is <see langword="null" />.
            /// </exception>
            /// <exception cref="ArgumentException">
            /// Thrown when the parameter name cannot be represented as a legal C# identifier.
            /// </exception>
            public string QueryIdentifier()
            {
                ArgumentNullException.ThrowIfNull(parameter);

                return ReservedCSharpNameMapper.Map(parameter.Name);
            }

            /// <summary>
            /// Queries the C# type of a parameter.
            /// </summary>
            /// <returns>
            /// <c>Guid</c> for a UUID and <c>bool</c> for a boolean.
            /// </returns>
            /// <remarks>
            /// Only the two types the client sends are mapped, so a parameter typed otherwise by a future
            /// export fails generation instead of being sent as a string.
            /// </remarks>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the parameter is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when the parameter is typed neither as a UUID nor as a boolean.
            /// </exception>
            public string QueryCSharpTypeName()
            {
                ArgumentNullException.ThrowIfNull(parameter);

                return parameter.Schema switch
                {
                    { Type: JsonSchemaType.String, Format: "uuid" } => "Guid",
                    { Type: JsonSchemaType.Boolean } => "bool",
                    _ => throw new InvalidOperationException($"Parameter '{parameter.Name}' is typed neither as a UUID nor as a boolean, so it has no C# type.")
                };
            }

            /// <summary>
            /// Queries the C# default value of an optional parameter.
            /// </summary>
            /// <returns>
            /// The default the schema declares, or <c>false</c> when it declares none.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the parameter is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when the parameter is required, or is not a boolean whose default is a boolean.
            /// </exception>
            public string QueryCSharpDefaultValue()
            {
                ArgumentNullException.ThrowIfNull(parameter);

                if (parameter.Required || parameter.Schema is not { Type: JsonSchemaType.Boolean })
                {
                    throw new InvalidOperationException($"Parameter '{parameter.Name}' is not an optional boolean, so it has no C# default value.");
                }

                return parameter.Schema.Default?.GetValueKind() switch
                {
                    null or JsonValueKind.False => "false",
                    JsonValueKind.True => "true",
                    _ => throw new InvalidOperationException($"Parameter '{parameter.Name}' declares a default that is not a boolean.")
                };
            }

            /// <summary>
            /// Queries the documentation of a parameter.
            /// </summary>
            /// <returns>
            /// The description of the parameter, or a sentence naming it when the export carries none -
            /// for example <c>The identifier of the organization.</c> for <c>organizationId</c>.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the parameter is <see langword="null" />.
            /// </exception>
            public string QueryDocumentation()
            {
                ArgumentNullException.ThrowIfNull(parameter);

                if (!string.IsNullOrWhiteSpace(parameter.Description))
                {
                    return parameter.Description.Trim();
                }

                return parameter.Name.EndsWith(IdentifierSuffix, StringComparison.Ordinal) && parameter.Name.Length > IdentifierSuffix.Length
                    ? $"The identifier of the {parameter.Name[..^IdentifierSuffix.Length].Humanize(LetterCasing.LowerCase)}."
                    : $"The {parameter.Name.Humanize(LetterCasing.LowerCase)}.";
            }
        }
    }
}
