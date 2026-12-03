// ------------------------------------------------------------------------------------------------
//  <copyright file="OpenApiSchemaExtensions.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.CodeGenerator.Extensions
{
    using Microsoft.OpenApi;

    /// <summary>
    /// Provides Mycelium-specific queries for the OpenAPI schemas that type a request or a response body.
    /// </summary>
    public static class OpenApiSchemaExtensions
    {
        /// <summary>
        /// The property that discriminates a data transfer object within a mixed collection.
        /// </summary>
        private const string TypeDiscriminator = "@type";

        /// <param name="schema">
        /// The OpenAPI schema that is queried.
        /// </param>
        extension(IOpenApiSchema schema)
        {
            /// <summary>
            /// Queries whether a schema is an array.
            /// </summary>
            /// <returns>
            /// <see langword="true" /> when the schema types an array that declares its items.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the schema is <see langword="null" />.
            /// </exception>
            public bool QueryIsCollection()
            {
                ArgumentNullException.ThrowIfNull(schema);

                return schema.Type is { } type && type.HasFlag(JsonSchemaType.Array) && schema.Items != null;
            }

            /// <summary>
            /// Queries whether a schema is the union of data transfer objects discriminated by their
            /// <c>@type</c>.
            /// </summary>
            /// <returns>
            /// <see langword="true" /> when the schema is a <c>oneOf</c> discriminated by <c>@type</c>.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the schema is <see langword="null" />.
            /// </exception>
            public bool QueryIsDiscriminatedUnion()
            {
                ArgumentNullException.ThrowIfNull(schema);

                return schema.OneOf is { Count: > 0 } && string.Equals(schema.Discriminator?.PropertyName, TypeDiscriminator, StringComparison.Ordinal);
            }

            /// <summary>
            /// Queries the name of the data transfer object class that a schema carries.
            /// </summary>
            /// <returns>
            /// The <c>@type</c> constant of the schema, or <see langword="null" /> when it declares none.
            /// </returns>
            /// <remarks>
            /// The constant is what the class is serialized as, so it names the class rather than the
            /// schema: a partial <c>OrganizationPatch</c> carries <c>Organization</c>, and is therefore
            /// sent as the complete <c>Organization</c>.
            /// </remarks>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the schema is <see langword="null" />.
            /// </exception>
            public string QueryClassName()
            {
                ArgumentNullException.ThrowIfNull(schema);

                if (schema.Properties is null || !schema.Properties.TryGetValue(TypeDiscriminator, out var discriminator))
                {
                    return null;
                }

                return string.IsNullOrWhiteSpace(discriminator?.Const) ? null : discriminator.Const;
            }

            /// <summary>
            /// Queries the name of the component that a schema references.
            /// </summary>
            /// <returns>
            /// The component name, or <see langword="null" /> when the schema is declared inline.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the schema is <see langword="null" />.
            /// </exception>
            public string QueryReferenceId()
            {
                ArgumentNullException.ThrowIfNull(schema);

                return (schema as OpenApiSchemaReference)?.Reference?.Id;
            }

            /// <summary>
            /// Queries the name of the C# type that a body element of a schema is read or written as.
            /// </summary>
            /// <returns>
            /// The interface of the union, prefixed by <c>I</c> as every generated interface is, for the
            /// union of data transfer objects; otherwise the data transfer object class.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the schema is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when the schema is neither a referenced union of data transfer objects nor a data
            /// transfer object.
            /// </exception>
            /// <exception cref="ArgumentException">
            /// Thrown when the name cannot be represented as a legal C# identifier.
            /// </exception>
            public string QueryDataTransferObjectTypeName()
            {
                ArgumentNullException.ThrowIfNull(schema);

                if (schema.QueryIsDiscriminatedUnion() && schema.QueryReferenceId() is { } unionName)
                {
                    return ReservedCSharpNameMapper.Map($"I{unionName}");
                }

                var className = schema.QueryClassName()
                                ?? throw new InvalidOperationException($"Schema '{schema.QueryReferenceId() ?? schema.Title ?? "inline"}' is neither a union discriminated by '{TypeDiscriminator}' nor a data transfer object carrying a '{TypeDiscriminator}' constant.");

                return ReservedCSharpNameMapper.Map(className);
            }
        }
    }
}
