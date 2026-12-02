// ------------------------------------------------------------------------------------------------
//  <copyright file="FunctionalDataServiceClient.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.REST
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;

    using Mycelium.SDK.DTO;
    using Mycelium.SDK.REST.Exceptions;
    using Mycelium.SDK.Serializer.Json;

    /// <summary>
    /// Calls the operations of the Mycelium Fabric Functional Data Service.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The operations are generated from the interface control document into the companion partials under
    /// <c>AutoGenRestClient</c>; this part sends a request, checks its status and reads its body once for all of
    /// them.
    /// </para>
    /// <para>
    /// Requests are sent relative to the <see cref="HttpClient.BaseAddress" /> of the client, which must be the
    /// absolute address of the server and end with a slash so that a gateway prefix is kept. The gateway
    /// authenticates every request, so a host attaches the bearer token of the user to the
    /// <see cref="HttpClient" /> it registers, typically through a <see cref="DelegatingHandler" />; the client
    /// itself never handles a credential.
    /// </para>
    /// </remarks>
    public partial class FunctionalDataServiceClient : IFunctionalDataServiceClient
    {
        /// <summary>
        /// The media type of every body the client sends and reads.
        /// </summary>
        private const string JsonMediaType = "application/json";

        /// <summary>
        /// The <c>@type</c> of the body the server answers a failed request with.
        /// </summary>
        private const string ErrorType = "Error";

        /// <summary>
        /// The options the request bodies are written with.
        /// </summary>
        private static readonly JsonWriterOptions JsonWriterOptions = new JsonWriterOptions();

        /// <summary>
        /// The client that sends the requests.
        /// </summary>
        private readonly HttpClient httpClient;

        /// <summary>
        /// The deserializer of the data transfer objects the server answers with.
        /// </summary>
        private readonly IDeSerializer deSerializer;

        /// <summary>
        /// The serializer of the data transfer objects the client sends.
        /// </summary>
        private readonly ISerializer serializer;

        /// <summary>
        /// Initializes a new instance of the <see cref="FunctionalDataServiceClient" /> class.
        /// </summary>
        /// <param name="httpClient">The client that sends the requests, addressed at the server.</param>
        /// <param name="deSerializer">The deserializer of the data transfer objects the server answers with.</param>
        /// <param name="serializer">The serializer of the data transfer objects the client sends.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null" />.</exception>
        public FunctionalDataServiceClient(HttpClient httpClient, IDeSerializer deSerializer, ISerializer serializer)
        {
            this.httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            this.deSerializer = deSerializer ?? throw new ArgumentNullException(nameof(deSerializer));
            this.serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
        }

        /// <summary>
        /// Throws when a required argument is <see langword="null" />.
        /// </summary>
        /// <param name="argument">The argument to check.</param>
        /// <param name="parameterName">The name of the parameter that carries the argument.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="argument" /> is <see langword="null" />.</exception>
        private static void ThrowIfNull(object argument, string parameterName)
        {
            if (argument == null)
            {
                throw new ArgumentNullException(parameterName);
            }
        }

        /// <summary>
        /// Sends a request to the server.
        /// </summary>
        /// <param name="method">The HTTP method of the request.</param>
        /// <param name="requestPath">The path of the request, relative to the address of the server.</param>
        /// <param name="content">The body of the request, or <see langword="null" /> when it has none.</param>
        /// <param name="cancellationToken">The token that cancels the request.</param>
        /// <returns>The response of the server, whatever its status code.</returns>
        private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string requestPath, HttpContent content, CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(method, new Uri(requestPath, UriKind.Relative));

            request.Content = content;
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(JsonMediaType));

            return await this.httpClient.SendAsync(request, cancellationToken);
        }

        /// <summary>
        /// Throws when the server answered with a status code that is not a success.
        /// </summary>
        /// <param name="response">The response of the server.</param>
        /// <param name="cancellationToken">The token that cancels the request.</param>
        /// <returns>A task that completes once the status code has been checked.</returns>
        /// <exception cref="FunctionalDataServiceException">
        /// Thrown when the status code is not a success; it carries the description of the <c>Error</c> the
        /// server answered with, when it answered with one.
        /// </exception>
        private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
        {
            if (response.IsSuccessStatusCode)
            {
                return;
            }

            var body = await ReadStringAsync(response.Content, cancellationToken);

            throw new FunctionalDataServiceException(response.StatusCode, ReadErrorDescription(body));
        }

        /// <summary>
        /// Reads the body of a response as text.
        /// </summary>
        /// <param name="content">The body of the response.</param>
        /// <param name="cancellationToken">The token that cancels the request.</param>
        /// <returns>The text of the body, empty when the response has none.</returns>
        private static Task<string> ReadStringAsync(HttpContent content, CancellationToken cancellationToken)
        {
#if NET5_0_OR_GREATER
            return content.ReadAsStringAsync(cancellationToken);
#else
            cancellationToken.ThrowIfCancellationRequested();

            return content == null ? Task.FromResult(string.Empty) : content.ReadAsStringAsync();
#endif
        }

        /// <summary>
        /// Opens the body of a response as a stream.
        /// </summary>
        /// <param name="content">The body of the response.</param>
        /// <param name="cancellationToken">The token that cancels the request.</param>
        /// <returns>The stream of the body, empty when the response has none.</returns>
        private static Task<Stream> ReadStreamAsync(HttpContent content, CancellationToken cancellationToken)
        {
#if NET5_0_OR_GREATER
            return content.ReadAsStreamAsync(cancellationToken);
#else
            cancellationToken.ThrowIfCancellationRequested();

            return content == null ? Task.FromResult<Stream>(new MemoryStream()) : content.ReadAsStreamAsync();
#endif
        }

        /// <summary>
        /// Reads the description of the <c>Error</c> a failed request was answered with.
        /// </summary>
        /// <param name="body">The body of the response.</param>
        /// <returns>
        /// The description, or <see langword="null" /> when the body is not an <c>Error</c> carrying one.
        /// </returns>
        private static string ReadErrorDescription(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
            {
                return null;
            }

            try
            {
                using var document = JsonDocument.Parse(body);

                var root = document.RootElement;

                var isError = root.ValueKind == JsonValueKind.Object
                              && root.TryGetProperty("@type", out var type)
                              && type.ValueKind == JsonValueKind.String
                              && type.GetString() == ErrorType;

                return isError && root.TryGetProperty("description", out var description) && description.ValueKind == JsonValueKind.String
                    ? description.GetString()
                    : null;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>
        /// Writes a data transfer object as the JSON body of a request.
        /// </summary>
        /// <param name="dto">The data transfer object to send.</param>
        /// <param name="cancellationToken">The token that cancels the request.</param>
        /// <returns>The body of the request.</returns>
        private Task<HttpContent> CreateContentAsync(IThing dto, CancellationToken cancellationToken)
        {
            return CreateContentAsync(stream => this.serializer.SerializeAsync(dto, stream, JsonWriterOptions, cancellationToken));
        }

        /// <summary>
        /// Writes data transfer objects as the JSON array body of a request.
        /// </summary>
        /// <param name="dtos">The data transfer objects to send.</param>
        /// <param name="cancellationToken">The token that cancels the request.</param>
        /// <returns>The body of the request.</returns>
        private Task<HttpContent> CreateContentAsync(IEnumerable<IThing> dtos, CancellationToken cancellationToken)
        {
            return CreateContentAsync(stream => this.serializer.SerializeAsync(dtos, stream, JsonWriterOptions, cancellationToken));
        }

        /// <summary>
        /// Writes the JSON body of a request.
        /// </summary>
        /// <param name="serialize">The action that writes the JSON to a stream.</param>
        /// <returns>The body of the request.</returns>
        private static async Task<HttpContent> CreateContentAsync(Func<Stream, Task> serialize)
        {
            using var stream = new MemoryStream();

            await serialize(stream);

            var content = new ByteArrayContent(stream.ToArray());
            content.Headers.ContentType = new MediaTypeHeaderValue(JsonMediaType);

            return content;
        }

        /// <summary>
        /// Reads the data transfer objects a request was answered with.
        /// </summary>
        /// <param name="response">The successful response of the server.</param>
        /// <param name="cancellationToken">The token that cancels the request.</param>
        /// <returns>The data transfer objects, in the order the server sent them.</returns>
        /// <exception cref="JsonException">Thrown when the body is not JSON data transfer objects.</exception>
        private async Task<IReadOnlyList<IThing>> ReadDataTransferObjectsAsync(HttpResponseMessage response, CancellationToken cancellationToken)
        {
            using var stream = await ReadStreamAsync(response.Content, cancellationToken);

            var dtos = await this.deSerializer.DeSerializeAsync(stream, cancellationToken);

            return dtos.ToArray();
        }

        /// <summary>
        /// Reads the session a request was answered with.
        /// </summary>
        /// <param name="response">The successful response of the server.</param>
        /// <param name="cancellationToken">The token that cancels the request.</param>
        /// <returns>The session.</returns>
        /// <exception cref="JsonException">
        /// Thrown when the body is not an object carrying a <see cref="User" /> <c>Account</c> and a boolean
        /// <c>PushAvailable</c>.
        /// </exception>
        private async Task<FunctionalDataServiceSession> ReadSessionAsync(HttpResponseMessage response, CancellationToken cancellationToken)
        {
            using var stream = await ReadStreamAsync(response.Content, cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, default, cancellationToken);

            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("Account", out var account)
                || account.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("PushAvailable", out var pushAvailable)
                || pushAvailable.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            {
                throw new JsonException("The session is not an object carrying an Account object and a boolean PushAvailable.");
            }

            using var accountStream = new MemoryStream(Encoding.UTF8.GetBytes(account.GetRawText()));

            var dtos = (await this.deSerializer.DeSerializeAsync(accountStream, cancellationToken)).ToArray();

            if (dtos is not [User user])
            {
                throw new JsonException("The Account of the session is not a User.");
            }

            return new FunctionalDataServiceSession(user, pushAvailable.GetBoolean());
        }
    }
}
