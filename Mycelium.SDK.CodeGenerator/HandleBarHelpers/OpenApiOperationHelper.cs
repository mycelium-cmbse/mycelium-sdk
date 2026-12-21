// ------------------------------------------------------------------------------------------------
//  <copyright file="OpenApiOperationHelper.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.CodeGenerator.HandleBarHelpers
{
    using System.Globalization;
    using System.Net;
    using System.Security;

    using HandlebarsDotNet;

    using Humanizer;

    using Microsoft.OpenApi;

    using Mycelium.SDK.CodeGenerator.Extensions;

    /// <summary>
    /// Provides Handlebars support for the OpenAPI operations that back a Carter route or a client method.
    /// </summary>
    public static class OpenApiOperationHelper
    {
        /// <summary>
        /// Registers the operation helpers.
        /// </summary>
        /// <param name="handlebars">
        /// The Handlebars environment in which the operation helpers are registered.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="handlebars"/> is <see langword="null" />.
        /// </exception>
        public static void RegisterOpenApiOperationHelper(this IHandlebars handlebars)
        {
            ArgumentNullException.ThrowIfNull(handlebars);

            handlebars.RegisterHelper("Operation.WriteHttpMethodName", (writer, _, arguments) =>
            {
                var searchResult = arguments.QuerySingle<SearchResult>("{{Operation.WriteHttpMethodName}}");

                writer.WriteSafeString(searchResult.QueryHttpMethodName());
            });

            handlebars.RegisterHelper("Operation.QueryIsPatch", (_, arguments) =>
            {
                var searchResult = arguments.QuerySingle<SearchResult>("{{Operation.QueryIsPatch}}");

                return searchResult.QueryIsPatch();
            });

            handlebars.RegisterHelper("Operation.QueryIsDelete", (_, arguments) =>
            {
                var searchResult = arguments.QuerySingle<SearchResult>("{{Operation.QueryIsDelete}}");

                return searchResult.QueryIsDelete();
            });

            handlebars.RegisterHelper("Operation.WriteXmlRequestLine", (writer, _, arguments) =>
            {
                var searchResult = arguments.QuerySingle<SearchResult>("{{Operation.WriteXmlRequestLine}}");

                writer.WriteSafeString(SecurityElement.Escape($"{searchResult.QueryHttpMethodName().ToUpperInvariant()} {searchResult.QueryPath()}"));
            });

            handlebars.RegisterHelper("Operation.WriteRouteTemplate", (writer, _, arguments) =>
            {
                var searchResult = arguments.QuerySingle<SearchResult>("{{Operation.WriteRouteTemplate}}");

                writer.WriteSafeString(searchResult.QueryRouteTemplate());
            });

            handlebars.RegisterHelper("Operation.WriteHandlerName", (writer, _, arguments) =>
            {
                var searchResult = arguments.QuerySingle<SearchResult>("{{Operation.WriteHandlerName}}");

                writer.WriteSafeString(searchResult.QueryHandlerName());
            });

            handlebars.RegisterHelper("Operation.QueryIsInternal", (_, arguments) =>
            {
                var searchResult = arguments.QuerySingle<SearchResult>("{{Operation.QueryIsInternal}}");

                return searchResult.QueryIsInternal();
            });

            handlebars.RegisterHelper("Operation.WriteMethodName", (writer, _, arguments) =>
            {
                var searchResult = arguments.QuerySingle<SearchResult>("{{Operation.WriteMethodName}}");

                writer.WriteSafeString(searchResult.QueryMethodName());
            });

            handlebars.RegisterHelper("Operation.WriteRequestPath", (writer, _, arguments) =>
            {
                var searchResult = arguments.QuerySingle<SearchResult>("{{Operation.WriteRequestPath}}");

                writer.WriteSafeString(searchResult.QueryRequestPath());
            });

            handlebars.RegisterHelper("Operation.QueryPathParameters", (_, arguments) =>
            {
                var searchResult = arguments.QuerySingle<SearchResult>("{{Operation.QueryPathParameters}}");

                return searchResult.QueryPathParameters();
            });

            handlebars.RegisterHelper("Operation.QueryQueryParameters", (_, arguments) =>
            {
                var searchResult = arguments.QuerySingle<SearchResult>("{{Operation.QueryQueryParameters}}");

                return searchResult.QueryQueryParameters();
            });

            handlebars.RegisterHelper("Operation.QueryHasRequestBody", (_, arguments) =>
            {
                var searchResult = arguments.QuerySingle<SearchResult>("{{Operation.QueryHasRequestBody}}");

                return searchResult.QueryHasRequestBody();
            });

            handlebars.RegisterHelper("Operation.QueryRequestBodyIsCollection", (_, arguments) =>
            {
                var searchResult = arguments.QuerySingle<SearchResult>("{{Operation.QueryRequestBodyIsCollection}}");

                return searchResult.QueryRequestBodyIsCollection();
            });

            handlebars.RegisterHelper("Operation.WriteRequestBodyTypeName", (writer, _, arguments) =>
            {
                var searchResult = arguments.QuerySingle<SearchResult>("{{Operation.WriteRequestBodyTypeName}}");

                writer.WriteSafeString(searchResult.QueryRequestBodyTypeName());
            });

            handlebars.RegisterHelper("Operation.WriteRequestBodyName", (writer, _, arguments) =>
            {
                var searchResult = arguments.QuerySingle<SearchResult>("{{Operation.WriteRequestBodyName}}");

                writer.WriteSafeString(searchResult.QueryRequestBodyName());
            });

            handlebars.RegisterHelper("Operation.QueryReturnsNothing", (_, arguments) =>
            {
                var searchResult = arguments.QuerySingle<SearchResult>("{{Operation.QueryReturnsNothing}}");

                return searchResult.QueryReturnsNothing();
            });

            handlebars.RegisterHelper("Operation.QueryReturnsDataTransferObjects", (_, arguments) =>
            {
                var searchResult = arguments.QuerySingle<SearchResult>("{{Operation.QueryReturnsDataTransferObjects}}");

                return searchResult.QueryReturnsDataTransferObjects();
            });

            handlebars.RegisterHelper("Operation.WriteResponseTypeName", (writer, _, arguments) =>
            {
                var searchResult = arguments.QuerySingle<SearchResult>("{{Operation.WriteResponseTypeName}}");

                writer.WriteSafeString(searchResult.QueryResponseTypeName());
            });

            handlebars.RegisterHelper("Operation.WriteResponseSchemaName", (writer, _, arguments) =>
            {
                var searchResult = arguments.QuerySingle<SearchResult>("{{Operation.WriteResponseSchemaName}}");

                writer.WriteSafeString(searchResult.QueryResponseSchemaName());
            });

            handlebars.RegisterHelper("Operation.WriteMappedResponseTypeName", (writer, _, arguments) =>
            {
                const string helperName = "{{Operation.WriteMappedResponseTypeName}}";

                if (arguments.Length < 3 || arguments.Length % 2 == 0 || arguments[0] is not SearchResult searchResult)
                {
                    throw new HandlebarsException($"{helperName} requires an operation followed by at least one key/value pair.");
                }

                writer.WriteSafeString(QueryMappedValue(arguments, searchResult.QueryResponseSchemaName(), helperName));
            });

            handlebars.RegisterHelper("Operation.WriteXmlSummary", (writer, _, arguments) =>
            {
                var searchResult = arguments.QuerySingle<SearchResult>("{{Operation.WriteXmlSummary}}");

                writer.WriteSafeString(WriteXmlSentence(searchResult.Operation?.Summary ?? searchResult.QueryMethodName()));
            });

            handlebars.RegisterHelper("Operation.QueryHasDescription", (_, arguments) =>
            {
                var searchResult = arguments.QuerySingle<SearchResult>("{{Operation.QueryHasDescription}}");

                return !string.IsNullOrWhiteSpace(searchResult.Operation?.Description);
            });

            handlebars.RegisterHelper("Operation.WriteXmlDescription", (writer, _, arguments) =>
            {
                var searchResult = arguments.QuerySingle<SearchResult>("{{Operation.WriteXmlDescription}}");

                writer.WriteSafeString(WriteXmlSentence(searchResult.Operation?.Description ?? string.Empty));
            });

            handlebars.RegisterHelper("Operation.WriteXmlResponseDocumentation", (writer, _, arguments) =>
            {
                var searchResult = arguments.QuerySingle<SearchResult>("{{Operation.WriteXmlResponseDocumentation}}");

                writer.WriteSafeString(WriteXmlSentence(searchResult.QueryResponseDocumentation() ?? "The response."));
            });

            handlebars.RegisterHelper("Operation.QueryErrorStatusCodes", (_, arguments) =>
            {
                var searchResult = arguments.QuerySingle<SearchResult>("{{Operation.QueryErrorStatusCodes}}");

                return searchResult.QueryErrorStatusCodes();
            });

            handlebars.RegisterHelper("Operation.WriteSuccessStatusCode", (writer, _, arguments) =>
            {
                var searchResult = arguments.QuerySingle<SearchResult>("{{Operation.WriteSuccessStatusCode}}");

                writer.WriteSafeString(searchResult.QuerySuccessStatusCode().ToString(CultureInfo.InvariantCulture));
            });

            handlebars.RegisterHelper("Operation.QueryErrorStatusCodeValues", (_, arguments) =>
            {
                var searchResult = arguments.QuerySingle<SearchResult>("{{Operation.QueryErrorStatusCodeValues}}");

                return searchResult.QueryErrorStatusCodeValues();
            });

            handlebars.RegisterHelper("Operation.QueryHasDefaultInternalServerErrorResponse", (_, arguments) =>
            {
                var searchResult = arguments.QuerySingle<SearchResult>("{{Operation.QueryHasDefaultInternalServerErrorResponse}}");

                return searchResult.QueryHasDefaultInternalServerErrorResponse();
            });

            handlebars.RegisterHelper("Operation.WriteErrorStatusCodes", (writer, _, arguments) =>
            {
                var searchResult = arguments.QuerySingle<SearchResult>("{{Operation.WriteErrorStatusCodes}}");

                var statusCodes = searchResult.QueryErrorStatusCodes()
                    .Select(statusCode => int.TryParse(statusCode, out var code) && Enum.IsDefined(typeof(HttpStatusCode), code)
                        ? $"{statusCode} ({((HttpStatusCode)code).ToString().Humanize(LetterCasing.Title)})"
                        : statusCode)
                    .ToArray();

                writer.WriteSafeString(statusCodes.Length < 2 ? string.Concat(statusCodes) : $"{string.Join(", ", statusCodes[..^1])} or {statusCodes[^1]}");
            });
        }

        /// <summary>
        /// Writes a text as one XML documentation sentence.
        /// </summary>
        /// <param name="text">
        /// The text to write.
        /// </param>
        /// <returns>
        /// The trimmed, XML-escaped text, ending in a full stop.
        /// </returns>
        private static string WriteXmlSentence(string text)
        {
            var sentence = SecurityElement.Escape(text.Trim());

            return sentence.Length == 0 || sentence.EndsWith('.') ? sentence : $"{sentence}.";
        }

        /// <summary>
        /// Queries the value that a key maps onto in the reviewed table of a template.
        /// </summary>
        /// <param name="arguments">
        /// The Handlebars helper arguments, holding the key/value pairs from the second position onwards.
        /// </param>
        /// <param name="key">
        /// The key to map.
        /// </param>
        /// <param name="helperName">
        /// The helper name used in validation messages.
        /// </param>
        /// <returns>
        /// The mapped value.
        /// </returns>
        /// <exception cref="HandlebarsException">
        /// Thrown when a key or value is not a string, or when the key has no mapping.
        /// </exception>
        private static string QueryMappedValue(Arguments arguments, string key, string helperName)
        {
            for (var index = 1; index < arguments.Length; index += 2)
            {
                if (arguments[index] is not string candidate || arguments[index + 1] is not string value)
                {
                    throw new HandlebarsException($"{helperName} requires string key/value pairs.");
                }

                if (string.Equals(candidate, key, StringComparison.Ordinal))
                {
                    return value;
                }
            }

            throw new HandlebarsException($"{helperName} has no mapping for '{key}'.");
        }
    }
}
