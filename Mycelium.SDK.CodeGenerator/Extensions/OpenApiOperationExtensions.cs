// ------------------------------------------------------------------------------------------------
//  <copyright file="OpenApiOperationExtensions.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.CodeGenerator.Extensions
{
    using System.Globalization;
    using System.Text.Json;

    using Humanizer;

    using Microsoft.OpenApi;

    /// <summary>
    /// Provides Mycelium-specific queries for the OpenAPI operations that back a Carter route or a client
    /// method.
    /// </summary>
    public static class OpenApiOperationExtensions
    {
        /// <summary>
        /// The extension that marks an operation served to the infrastructure rather than to a client.
        /// </summary>
        private const string InternalExtensionName = "x-internal";

        /// <summary>
        /// The suffix appended to the name of every asynchronous client method.
        /// </summary>
        private const string AsyncMethodSuffix = "Async";

        /// <summary>
        /// The first digit shared by every success status code.
        /// </summary>
        private const string SuccessStatusCodePrefix = "2";

        /// <summary>
        /// The key of the response that stands for every undeclared status code.
        /// </summary>
        private const string DefaultResponseKey = "default";

        /// <summary>
        /// The key of the response that answers with an internal server error.
        /// </summary>
        private const string InternalServerErrorStatusCode = "500";

        /// <summary>
        /// The only media type the client sends and reads.
        /// </summary>
        private const string JsonMediaType = "application/json";

        /// <summary>
        /// The order in which HTTP methods are emitted for a single path.
        /// </summary>
        /// <remarks>
        /// The walker visits paths in document order, which the specification does not guarantee across
        /// exports. Emission order is therefore imposed here so that generated output is deterministic.
        /// </remarks>
        private static readonly string[] HttpMethodOrder = ["GET", "POST", "PUT", "DELETE", "PATCH", "HEAD", "OPTIONS", "TRACE"];

        /// <param name="searchResult">
        /// The search result that locates the OpenAPI operation.
        /// </param>
        extension(SearchResult searchResult)
        {
            /// <summary>
            /// Queries the deterministic sort key of an operation.
            /// </summary>
            /// <returns>
            /// The zero-based rank of the operation's HTTP method.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the operation is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when the operation uses an HTTP method that has no defined emission order.
            /// </exception>
            public int QueryHttpMethodRank()
            {
                ArgumentNullException.ThrowIfNull(searchResult);

                var httpMethod = QueryHttpMethod(searchResult).Method;
                var rank = Array.IndexOf(HttpMethodOrder, httpMethod);

                if (rank < 0)
                {
                    throw new InvalidOperationException($"Operation '{searchResult.Describe()}' uses HTTP method '{httpMethod}', which has no defined emission order.");
                }

                return rank;
            }

            /// <summary>
            /// Queries the path of an operation as it appears in the OpenAPI document.
            /// </summary>
            /// <returns>
            /// The templated path of the operation.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the operation is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when the operation has no path.
            /// </exception>
            public string QueryPath()
            {
                ArgumentNullException.ThrowIfNull(searchResult);

                var path = searchResult.CurrentKeys?.Path;

                if (string.IsNullOrWhiteSpace(path))
                {
                    throw new InvalidOperationException($"Operation '{searchResult.Operation?.OperationId}' has no path.");
                }

                return path;
            }

            /// <summary>
            /// Queries the single OpenAPI tag that owns an operation.
            /// </summary>
            /// <returns>
            /// The name of the tag that owns the operation.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the operation is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when the operation carries no tag, because the generated module for it would have
            /// no name.
            /// </exception>
            public string QueryTag()
            {
                ArgumentNullException.ThrowIfNull(searchResult);

                var tag = searchResult.Operation?.Tags
                    ?.Select(operationTag => operationTag.Name)
                    .FirstOrDefault(name => !string.IsNullOrWhiteSpace(name));

                if (string.IsNullOrWhiteSpace(tag))
                {
                    throw new InvalidOperationException($"Operation '{searchResult.Describe()}' carries no tag, so it cannot be assigned to a Carter module.");
                }

                return tag;
            }

            /// <summary>
            /// Queries the name of the Carter mapping method for an operation.
            /// </summary>
            /// <returns>
            /// The mapping method name without its <c>Map</c> prefix - for example <c>Get</c>.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the operation is <see langword="null" />.
            /// </exception>
            public string QueryHttpMethodName()
            {
                ArgumentNullException.ThrowIfNull(searchResult);

                return QueryHttpMethod(searchResult).Method.ToLowerInvariant().Pascalize();
            }

            /// <summary>
            /// Queries whether an operation is requested with the HTTP method <c>PATCH</c>.
            /// </summary>
            /// <returns>
            /// <see langword="true" /> when the operation changes part of a resource with <c>PATCH</c>.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the operation is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when the operation has no HTTP method.
            /// </exception>
            public bool QueryIsPatch()
            {
                ArgumentNullException.ThrowIfNull(searchResult);

                return QueryHttpMethod(searchResult) == HttpMethod.Patch;
            }

            /// <summary>
            /// Queries whether an operation is requested with the HTTP method <c>DELETE</c>.
            /// </summary>
            /// <returns>
            /// <see langword="true" /> when the operation deletes a resource with <c>DELETE</c>.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the operation is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when the operation has no HTTP method.
            /// </exception>
            public bool QueryIsDelete()
            {
                ArgumentNullException.ThrowIfNull(searchResult);

                return QueryHttpMethod(searchResult) == HttpMethod.Delete;
            }

            /// <summary>
            /// Queries the ASP.NET Core route template of an operation.
            /// </summary>
            /// <returns>
            /// The route template, with a <c>:guid</c> constraint on every path parameter that the
            /// specification types as a UUID.
            /// </returns>
            /// <remarks>
            /// Constraining a UUID placeholder makes a malformed identifier a routing miss rather than a
            /// binding fault deeper in the pipeline. Path parameters of any other type are left
            /// unconstrained; note that the specification types <c>datatypeId</c> as a URI, which cannot
            /// match a single path segment when it contains a slash.
            /// </remarks>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the operation is <see langword="null" />.
            /// </exception>
            public string QueryRouteTemplate()
            {
                ArgumentNullException.ThrowIfNull(searchResult);

                var routeTemplate = searchResult.QueryPath();

                foreach (var parameter in QueryUuidPathParameterNames(searchResult))
                {
                    routeTemplate = routeTemplate.Replace($"{{{parameter}}}", $"{{{parameter}:guid}}", StringComparison.Ordinal);
                }

                return routeTemplate;
            }

            /// <summary>
            /// Queries the name of the handler that an operation is mapped to.
            /// </summary>
            /// <returns>
            /// The handler name - for example <c>GetProjects</c> for the <c>getProjects</c> operation.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the operation is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when the operation has no identifier.
            /// </exception>
            /// <exception cref="ArgumentException">
            /// Thrown when the operation identifier cannot be represented as a legal C# identifier.
            /// </exception>
            public string QueryHandlerName()
            {
                ArgumentNullException.ThrowIfNull(searchResult);

                var operationId = searchResult.Operation?.OperationId;

                if (string.IsNullOrWhiteSpace(operationId))
                {
                    throw new InvalidOperationException($"Operation '{searchResult.Describe()}' has no operationId, so it has no handler name.");
                }

                return ReservedCSharpNameMapper.Map(operationId.Pascalize());
            }

            /// <summary>
            /// Queries whether an operation is served to the infrastructure in front of the server rather
            /// than to a client.
            /// </summary>
            /// <returns>
            /// <see langword="true" /> when the operation is marked <c>x-internal: true</c>.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the operation is <see langword="null" />.
            /// </exception>
            public bool QueryIsInternal()
            {
                ArgumentNullException.ThrowIfNull(searchResult);

                return searchResult.Operation?.Extensions is { } extensions
                       && extensions.TryGetValue(InternalExtensionName, out var extension)
                       && extension is JsonNodeExtension { Node: { } node }
                       && node.GetValueKind() == JsonValueKind.True;
            }

            /// <summary>
            /// Queries the name of the client method that calls an operation.
            /// </summary>
            /// <returns>
            /// The method name - for example <c>GetProjectsAsync</c> for the <c>getProjects</c> operation.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the operation is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when the operation has no identifier.
            /// </exception>
            /// <exception cref="ArgumentException">
            /// Thrown when the operation identifier cannot be represented as a legal C# identifier.
            /// </exception>
            public string QueryMethodName()
            {
                ArgumentNullException.ThrowIfNull(searchResult);

                return $"{searchResult.QueryHandlerName()}{AsyncMethodSuffix}";
            }

            /// <summary>
            /// Queries the path a client requests an operation at, relative to the address of the server.
            /// </summary>
            /// <returns>
            /// The path without its leading slash, each placeholder naming the C# identifier of its
            /// parameter so that the path is a valid interpolated string.
            /// </returns>
            /// <remarks>
            /// The path is relative so that it resolves beneath a server address that carries a path of its
            /// own, as a gateway prefix does.
            /// </remarks>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the operation is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when the operation has no path, or has a parameter that is neither in its path nor in
            /// its query.
            /// </exception>
            public string QueryRequestPath()
            {
                ArgumentNullException.ThrowIfNull(searchResult);

                var requestPath = searchResult.QueryPath().TrimStart('/');

                foreach (var parameter in searchResult.QueryPathParameters())
                {
                    requestPath = requestPath.Replace($"{{{parameter.Name}}}", $"{{{parameter.QueryIdentifier()}}}", StringComparison.Ordinal);
                }

                return requestPath;
            }

            /// <summary>
            /// Queries the parameters an operation takes in its path.
            /// </summary>
            /// <returns>
            /// The path parameters, in declaration order.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the operation is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when the operation has a parameter that is neither in its path nor in its query.
            /// </exception>
            public IReadOnlyList<IOpenApiParameter> QueryPathParameters()
            {
                ArgumentNullException.ThrowIfNull(searchResult);

                return QueryParameters(searchResult, ParameterLocation.Path);
            }

            /// <summary>
            /// Queries the parameters an operation takes in its query.
            /// </summary>
            /// <returns>
            /// The query parameters, in declaration order.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the operation is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when the operation has a parameter that is neither in its path nor in its query.
            /// </exception>
            public IReadOnlyList<IOpenApiParameter> QueryQueryParameters()
            {
                ArgumentNullException.ThrowIfNull(searchResult);

                return QueryParameters(searchResult, ParameterLocation.Query);
            }

            /// <summary>
            /// Queries whether an operation takes a request body.
            /// </summary>
            /// <returns>
            /// <see langword="true" /> when the operation declares a request body.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the operation is <see langword="null" />.
            /// </exception>
            public bool QueryHasRequestBody()
            {
                ArgumentNullException.ThrowIfNull(searchResult);

                return searchResult.Operation?.RequestBody != null;
            }

            /// <summary>
            /// Queries whether the request body of an operation is a collection.
            /// </summary>
            /// <returns>
            /// <see langword="true" /> when the request body is an array.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the operation is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when the operation has no request body, an optional one, or one that is not JSON.
            /// </exception>
            public bool QueryRequestBodyIsCollection()
            {
                ArgumentNullException.ThrowIfNull(searchResult);

                return QueryRequestBodySchema(searchResult).QueryIsCollection();
            }

            /// <summary>
            /// Queries the C# type of the request body of an operation, or of each of its elements when it
            /// is a collection.
            /// </summary>
            /// <returns>
            /// The data transfer object type - for example <c>Organization</c>, which a partial
            /// <c>OrganizationPatch</c> is sent as, or <c>IThing</c> for the union of every data transfer
            /// object.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the operation is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when the operation has no request body, an optional one, one that is not JSON, or
            /// one that is not typed by data transfer objects.
            /// </exception>
            public string QueryRequestBodyTypeName()
            {
                ArgumentNullException.ThrowIfNull(searchResult);

                return QueryElementSchema(QueryRequestBodySchema(searchResult)).QueryDataTransferObjectTypeName();
            }

            /// <summary>
            /// Queries the C# identifier of the parameter that carries the request body of an operation.
            /// </summary>
            /// <returns>
            /// The camel-cased name of the data transfer object, pluralized for a collection - for example
            /// <c>organization</c>, <c>branchProtectionRules</c> or <c>things</c>.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the operation is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when the operation has no request body, an optional one, one that is not JSON, or
            /// one that is not typed by data transfer objects.
            /// </exception>
            /// <exception cref="ArgumentException">
            /// Thrown when the name cannot be represented as a legal C# identifier.
            /// </exception>
            public string QueryRequestBodyName()
            {
                ArgumentNullException.ThrowIfNull(searchResult);

                var schema = QueryRequestBodySchema(searchResult);
                var elementSchema = QueryElementSchema(schema);

                var elementName = elementSchema.QueryIsDiscriminatedUnion()
                    ? elementSchema.QueryReferenceId()
                    : elementSchema.QueryClassName();

                if (string.IsNullOrWhiteSpace(elementName))
                {
                    throw new InvalidOperationException($"Operation '{searchResult.Describe()}' has a request body that is not typed by data transfer objects.");
                }

                return ReservedCSharpNameMapper.Map(schema.QueryIsCollection() ? elementName.Pluralize().Camelize() : elementName.Camelize());
            }

            /// <summary>
            /// Queries the C# identifiers that the parameters and the request body of an operation are
            /// written as.
            /// </summary>
            /// <returns>
            /// The identifiers of the path parameters, of the request body when the operation takes one and
            /// of the query parameters, in that order.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the operation is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when the operation has a parameter that is neither in its path nor in its query, or a
            /// request body that is optional, not JSON or not typed by data transfer objects.
            /// </exception>
            /// <exception cref="ArgumentException">
            /// Thrown when a name cannot be represented as a legal C# identifier.
            /// </exception>
            public IReadOnlyList<string> QueryParameterIdentifiers()
            {
                ArgumentNullException.ThrowIfNull(searchResult);

                string[] requestBodyIdentifiers = searchResult.QueryHasRequestBody() ? [searchResult.QueryRequestBodyName()] : [];

                return
                [
                    ..searchResult.QueryPathParameters().Select(parameter => parameter.QueryIdentifier()),
                    ..requestBodyIdentifiers,
                    ..searchResult.QueryQueryParameters().Select(parameter => parameter.QueryIdentifier())
                ];
            }

            /// <summary>
            /// Queries whether an operation answers without content.
            /// </summary>
            /// <returns>
            /// <see langword="true" /> when the success response of the operation declares no content.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the operation is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when the operation does not declare exactly one success response.
            /// </exception>
            public bool QueryReturnsNothing()
            {
                ArgumentNullException.ThrowIfNull(searchResult);

                return QuerySuccessResponse(searchResult).Content is not { Count: > 0 };
            }

            /// <summary>
            /// Queries whether an operation answers with a collection of data transfer objects.
            /// </summary>
            /// <returns>
            /// <see langword="true" /> when the success response is an array of the union of every data
            /// transfer object.
            /// </returns>
            /// <remarks>
            /// The union, rather than the class an operation is about, is what a client reads: the include
            /// parameters add the referenced and composed objects of other classes to the same array.
            /// </remarks>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the operation is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when the operation does not declare exactly one success response, or declares one
            /// that is not JSON.
            /// </exception>
            public bool QueryReturnsDataTransferObjects()
            {
                ArgumentNullException.ThrowIfNull(searchResult);

                if (searchResult.QueryReturnsNothing())
                {
                    return false;
                }

                var schema = QueryResponseSchema(searchResult);

                return schema.QueryIsCollection() && schema.Items.QueryIsDiscriminatedUnion();
            }

            /// <summary>
            /// Queries the C# type of each data transfer object an operation answers with.
            /// </summary>
            /// <returns>
            /// The interface of the union of every data transfer object - <c>IThing</c>.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the operation is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when the operation does not answer with a collection of data transfer objects.
            /// </exception>
            public string QueryResponseTypeName()
            {
                ArgumentNullException.ThrowIfNull(searchResult);

                if (!searchResult.QueryReturnsDataTransferObjects())
                {
                    throw new InvalidOperationException($"Operation '{searchResult.Describe()}' does not answer with a collection of data transfer objects.");
                }

                return QueryResponseSchema(searchResult).Items.QueryDataTransferObjectTypeName();
            }

            /// <summary>
            /// Queries the name of the component schema of a response that is not made of data transfer
            /// objects.
            /// </summary>
            /// <returns>
            /// The component name - for example <c>Session</c> - which the reviewed table of the template
            /// maps onto its hand-written C# type.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the operation is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when the success response is anything other than a single referenced schema that is
            /// not a data transfer object.
            /// </exception>
            public string QueryResponseSchemaName()
            {
                ArgumentNullException.ThrowIfNull(searchResult);

                var schema = searchResult.QueryReturnsNothing() ? null : QueryResponseSchema(searchResult);

                if (schema is null || schema.QueryIsCollection() || schema.QueryIsDiscriminatedUnion() || schema.QueryClassName() != null || schema.QueryReferenceId() is not { } schemaName)
                {
                    throw new InvalidOperationException($"Operation '{searchResult.Describe()}' answers with a response the client cannot read: only nothing, an array of data transfer objects or a single referenced schema that is not a data transfer object are read.");
                }

                return schemaName;
            }

            /// <summary>
            /// Queries the documentation of the success response of an operation.
            /// </summary>
            /// <returns>
            /// The description of the success response, or <see langword="null" /> when it carries none.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the operation is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when the operation does not declare exactly one success response.
            /// </exception>
            public string QueryResponseDocumentation()
            {
                ArgumentNullException.ThrowIfNull(searchResult);

                var description = QuerySuccessResponse(searchResult).Description;

                return string.IsNullOrWhiteSpace(description) ? null : description.Trim();
            }

            /// <summary>
            /// Queries the error status codes an operation declares.
            /// </summary>
            /// <returns>
            /// The status codes that are neither a success nor the default response, in ascending order.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the operation is <see langword="null" />.
            /// </exception>
            public IReadOnlyList<string> QueryErrorStatusCodes()
            {
                ArgumentNullException.ThrowIfNull(searchResult);

                return (searchResult.Operation?.Responses?.Keys.AsEnumerable() ?? [])
                    .Where(statusCode => !statusCode.StartsWith(SuccessStatusCodePrefix, StringComparison.Ordinal))
                    .Where(statusCode => !string.Equals(statusCode, DefaultResponseKey, StringComparison.Ordinal))
                    .OrderBy(statusCode => statusCode, StringComparer.Ordinal)
                    .ToArray();
            }

            /// <summary>
            /// Queries the status code of the success response of an operation.
            /// </summary>
            /// <returns>
            /// The status code - for example <c>200</c>, <c>201</c> or <c>204</c>.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the operation is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when the operation does not declare exactly one success response, or declares it under
            /// a key that is not a single status code, such as the range <c>2XX</c>.
            /// </exception>
            public int QuerySuccessStatusCode()
            {
                ArgumentNullException.ThrowIfNull(searchResult);

                var statusCode = QuerySuccessResponseEntry(searchResult).Key;

                if (!int.TryParse(statusCode, NumberStyles.None, CultureInfo.InvariantCulture, out var code))
                {
                    throw new InvalidOperationException($"Operation '{searchResult.Describe()}' declares its success response under '{statusCode}', which is not a single status code.");
                }

                return code;
            }

            /// <summary>
            /// Queries each error status code an operation declares, as an integer.
            /// </summary>
            /// <returns>
            /// The status codes that are neither a success nor the default response, in ascending order.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the operation is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when the operation declares an error response under a key that is neither a single
            /// status code nor <c>default</c>, such as the range <c>4XX</c>.
            /// </exception>
            public IReadOnlyList<int> QueryErrorStatusCodeValues()
            {
                ArgumentNullException.ThrowIfNull(searchResult);

                return searchResult.QueryErrorStatusCodes()
                    .Select(statusCode => int.TryParse(statusCode, NumberStyles.None, CultureInfo.InvariantCulture, out var code)
                        ? code
                        : throw new InvalidOperationException($"Operation '{searchResult.Describe()}' declares an error response under '{statusCode}', which is not a single status code."))
                    .Order()
                    .ToArray();
            }

            /// <summary>
            /// Queries whether the <c>default</c> response of an operation is the one that stands for status
            /// code <c>500</c>.
            /// </summary>
            /// <returns>
            /// <see langword="true" /> when the operation declares a <c>default</c> response and declares no
            /// response under <c>500</c> of its own.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the operation is <see langword="null" />.
            /// </exception>
            public bool QueryHasDefaultInternalServerErrorResponse()
            {
                ArgumentNullException.ThrowIfNull(searchResult);

                return searchResult.Operation?.Responses is { } responses
                       && responses.ContainsKey(DefaultResponseKey)
                       && !responses.ContainsKey(InternalServerErrorStatusCode);
            }

            /// <summary>
            /// Returns a readable description of an operation for use in error messages.
            /// </summary>
            /// <returns>
            /// The HTTP method and path of the operation.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the operation is <see langword="null" />.
            /// </exception>
            public string Describe()
            {
                ArgumentNullException.ThrowIfNull(searchResult);

                return $"{searchResult.CurrentKeys?.Operation?.Method} {searchResult.CurrentKeys?.Path}";
            }
        }

        /// <summary>
        /// Queries the HTTP method of an operation.
        /// </summary>
        /// <param name="searchResult">
        /// The operation whose HTTP method is queried.
        /// </param>
        /// <returns>
        /// The HTTP method of the operation.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the operation has no HTTP method.
        /// </exception>
        private static HttpMethod QueryHttpMethod(SearchResult searchResult)
        {
            return searchResult.CurrentKeys?.Operation ?? throw new InvalidOperationException($"Operation '{searchResult.Operation?.OperationId}' has no HTTP method.");
        }

        /// <summary>
        /// Queries the names of the path parameters that the specification types as a UUID.
        /// </summary>
        /// <param name="searchResult">
        /// The operation whose path parameters are queried.
        /// </param>
        /// <returns>
        /// The names of the UUID-typed path parameters.
        /// </returns>
        private static IEnumerable<string> QueryUuidPathParameterNames(SearchResult searchResult)
        {
            return (searchResult.Operation?.Parameters ?? [])
                .Where(parameter => parameter.In == ParameterLocation.Path)
                .Where(parameter => string.Equals(parameter.Schema?.Format, "uuid", StringComparison.Ordinal))
                .Select(parameter => parameter.Name)
                .Where(name => !string.IsNullOrWhiteSpace(name));
        }

        /// <summary>
        /// Queries the parameters an operation takes in one location.
        /// </summary>
        /// <param name="searchResult">
        /// The operation whose parameters are queried.
        /// </param>
        /// <param name="location">
        /// The location of the parameters.
        /// </param>
        /// <returns>
        /// The parameters in that location, in declaration order.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the operation has a parameter that is neither in its path nor in its query, which a
        /// client does not send.
        /// </exception>
        private static IOpenApiParameter[] QueryParameters(SearchResult searchResult, ParameterLocation location)
        {
            var parameters = searchResult.Operation?.Parameters ?? [];

            if (parameters.FirstOrDefault(parameter => parameter.In is not (ParameterLocation.Path or ParameterLocation.Query)) is { } unsupportedParameter)
            {
                throw new InvalidOperationException($"Operation '{searchResult.Describe()}' takes parameter '{unsupportedParameter.Name}' in its {unsupportedParameter.In}, which the client does not send.");
            }

            return parameters.Where(parameter => parameter.In == location).ToArray();
        }

        /// <summary>
        /// Queries the schema of the request body of an operation.
        /// </summary>
        /// <param name="searchResult">
        /// The operation whose request body is queried.
        /// </param>
        /// <returns>
        /// The schema of the JSON request body.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the operation has no request body, an optional one, or one that is not JSON.
        /// </exception>
        private static IOpenApiSchema QueryRequestBodySchema(SearchResult searchResult)
        {
            var requestBody = searchResult.Operation?.RequestBody
                              ?? throw new InvalidOperationException($"Operation '{searchResult.Describe()}' has no request body.");

            if (!requestBody.Required)
            {
                throw new InvalidOperationException($"Operation '{searchResult.Describe()}' has an optional request body, which the client does not send.");
            }

            return QueryJsonSchema(searchResult, requestBody.Content, "request body");
        }

        /// <summary>
        /// Queries the single success response of an operation.
        /// </summary>
        /// <param name="searchResult">
        /// The operation whose success response is queried.
        /// </param>
        /// <returns>
        /// The success response.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the operation does not declare exactly one success response.
        /// </exception>
        private static IOpenApiResponse QuerySuccessResponse(SearchResult searchResult)
        {
            return QuerySuccessResponseEntry(searchResult).Value;
        }

        /// <summary>
        /// Queries the single success response of an operation together with the key it is declared under.
        /// </summary>
        /// <param name="searchResult">
        /// The operation whose success response is queried.
        /// </param>
        /// <returns>
        /// The status code key and the success response.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the operation does not declare exactly one success response.
        /// </exception>
        private static KeyValuePair<string, IOpenApiResponse> QuerySuccessResponseEntry(SearchResult searchResult)
        {
            var successResponses = (searchResult.Operation?.Responses ?? [])
                .Where(response => response.Key.StartsWith(SuccessStatusCodePrefix, StringComparison.Ordinal))
                .ToArray();

            if (successResponses.Length != 1)
            {
                throw new InvalidOperationException($"Operation '{searchResult.Describe()}' declares {successResponses.Length} success responses; exactly one is expected.");
            }

            return successResponses[0];
        }

        /// <summary>
        /// Queries the schema of the success response of an operation.
        /// </summary>
        /// <param name="searchResult">
        /// The operation whose success response is queried.
        /// </param>
        /// <returns>
        /// The schema of the JSON success response.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the operation does not declare exactly one success response, or declares one that
        /// is not JSON.
        /// </exception>
        private static IOpenApiSchema QueryResponseSchema(SearchResult searchResult)
        {
            return QueryJsonSchema(searchResult, QuerySuccessResponse(searchResult).Content, "success response");
        }

        /// <summary>
        /// Queries the schema of a body that is JSON only.
        /// </summary>
        /// <param name="searchResult">
        /// The operation whose body is queried.
        /// </param>
        /// <param name="content">
        /// The content of the body, keyed by media type.
        /// </param>
        /// <param name="bodyName">
        /// The name of the body used in error messages.
        /// </param>
        /// <returns>
        /// The schema of the JSON body.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the body is not declared as JSON only, or declares no schema.
        /// </exception>
        private static IOpenApiSchema QueryJsonSchema(SearchResult searchResult, IDictionary<string, IOpenApiMediaType> content, string bodyName)
        {
            if (content is not { Count: 1 } || !content.TryGetValue(JsonMediaType, out var mediaType) || mediaType?.Schema is null)
            {
                throw new InvalidOperationException($"Operation '{searchResult.Describe()}' has a {bodyName} that is not declared as '{JsonMediaType}' only.");
            }

            return mediaType.Schema;
        }

        /// <summary>
        /// Queries the schema of a body, or of each of its elements when it is a collection.
        /// </summary>
        /// <param name="schema">
        /// The schema of the body.
        /// </param>
        /// <returns>
        /// The schema of the items of a collection, otherwise the schema itself.
        /// </returns>
        private static IOpenApiSchema QueryElementSchema(IOpenApiSchema schema) => schema.QueryIsCollection() ? schema.Items : schema;
    }
}
