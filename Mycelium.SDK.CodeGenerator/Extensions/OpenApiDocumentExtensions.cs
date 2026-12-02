// ------------------------------------------------------------------------------------------------
//  <copyright file="OpenApiDocumentExtensions.cs" company="Starion Group S.A.">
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
    /// Provides Mycelium-specific queries for an OpenAPI document.
    /// </summary>
    public static class OpenApiDocumentExtensions
    {
        /// <param name="document">
        /// The OpenAPI document that is queried.
        /// </param>
        extension(OpenApiDocument document)
        {
            /// <summary>
            /// Queries the operations of a document, grouped by the tag that owns them.
            /// </summary>
            /// <returns>
            /// One group per tag, ordered by tag name, each containing the operations of that tag
            /// ordered by path and then by HTTP method.
            /// </returns>
            /// <remarks>
            /// <see cref="OpenApiWalker" /> visits paths in document order, which the specification does
            /// not guarantee across exports. The operations are therefore sorted before they are grouped
            /// - grouping preserves the order of the source sequence within each group - so that the
            /// generated output is byte-for-byte deterministic.
            /// </remarks>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the document is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when an operation carries no tag, has no path, or uses an HTTP method that has no
            /// defined emission order.
            /// </exception>
            public IReadOnlyList<IGrouping<string, SearchResult>> QueryOperationGroups()
            {
                ArgumentNullException.ThrowIfNull(document);

                return GroupOperations(QueryOperations(document));
            }

            /// <summary>
            /// Queries the operations of a document that a client calls, grouped by the tag that owns them.
            /// </summary>
            /// <returns>
            /// One group per tag that owns at least one client operation, ordered by tag name, each
            /// containing its client operations ordered by path and then by HTTP method.
            /// </returns>
            /// <remarks>
            /// An operation marked <c>x-internal</c> is served to the infrastructure in front of the server,
            /// never to a client, so it is left out; a tag that owns only such operations yields no group.
            /// </remarks>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the document is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when an operation carries no tag, has no path, or uses an HTTP method that has no
            /// defined emission order.
            /// </exception>
            public IReadOnlyList<IGrouping<string, SearchResult>> QueryClientOperationGroups()
            {
                ArgumentNullException.ThrowIfNull(document);

                return GroupOperations(QueryOperations(document).Where(searchResult => !searchResult.QueryIsInternal()));
            }
        }

        /// <summary>
        /// Queries every operation of a document.
        /// </summary>
        /// <param name="document">
        /// The OpenAPI document that is queried.
        /// </param>
        /// <returns>
        /// The operations of the document, in document order.
        /// </returns>
        private static IEnumerable<SearchResult> QueryOperations(OpenApiDocument document)
        {
            var operationSearch = new OperationSearch((_, _, _) => true);

            new OpenApiWalker(operationSearch).Walk(document);

            return operationSearch.SearchResults;
        }

        /// <summary>
        /// Groups operations by the tag that owns them, in a deterministic order.
        /// </summary>
        /// <param name="operations">
        /// The operations to group.
        /// </param>
        /// <returns>
        /// One group per tag, ordered by tag name, each containing the operations of that tag ordered by
        /// path and then by HTTP method.
        /// </returns>
        private static IReadOnlyList<IGrouping<string, SearchResult>> GroupOperations(IEnumerable<SearchResult> operations)
        {
            return operations
                .OrderBy(searchResult => searchResult.QueryPath(), StringComparer.Ordinal)
                .ThenBy(searchResult => searchResult.QueryHttpMethodRank())
                .GroupBy(searchResult => searchResult.QueryTag(), StringComparer.Ordinal)
                .OrderBy(group => group.Key, StringComparer.Ordinal)
                .ToArray();
        }
    }
}
