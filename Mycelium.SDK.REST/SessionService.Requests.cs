// ------------------------------------------------------------------------------------------------
//  <copyright file="SessionService.Requests.cs" company="Starion Group S.A.">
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
    using System.Net;
    using System.Threading;
    using System.Threading.Tasks;

    using ErrorOr;

    using SysML2.NET.PSM;
    using SysML2.NET.REST.Exceptions;

    using SySML2.NET.REST;

    using Project = SysML2.NET.PSM.DTO.Project;

    public sealed partial class SessionService
    {
        /// <summary>Retires the previous connection and queues opening on the native reader.</summary>
        /// <param name="serverAddress">The absolute server address.</param>
        /// <param name="cancellationToken">The admission and request cancellation token.</param>
        /// <returns>The projects or a session error.</returns>
        /// <exception cref="ArgumentNullException">The address is null.</exception>
        /// <exception cref="ArgumentException">The address is relative.</exception>
        public Task<ErrorOr<IReadOnlyList<Project>>> OpenAsync(Uri serverAddress, CancellationToken cancellationToken = default)
        {
            var address = serverAddress ?? throw new ArgumentNullException(nameof(serverAddress));

            if (!address.IsAbsoluteUri)
            {
                throw new ArgumentException("The address of the server must be absolute.", nameof(serverAddress));
            }

            CancellationTokenSource retired;
            CancellationToken lifetime;
            Task<ErrorOr<IReadOnlyList<Project>>> opening;

            lock (this.admission)
            {
                if (this.disposed)
                {
                    return Task.FromResult<ErrorOr<IReadOnlyList<Project>>>(this.DisconnectedError);
                }

                retired = this.connection;
                this.connection = new CancellationTokenSource();
                lifetime = this.connection.Token;
                this.PublishRevision(null);
                opening = this.EnqueueAsync(token => this.OpenCoreAsync(address, lifetime, token), lifetime, cancellationToken);
            }

            this.CancelConnection(retired);
            return this.CompleteAsync(opening, lifetime, cancellationToken);
        }

        /// <summary>Reads the projects of the current connection without queuing a mutation.</summary>
        /// <param name="queryParameters">The first page parameters, read without mutation.</param>
        /// <param name="cancellationToken">The admission and request cancellation token.</param>
        /// <returns>The project list or a session error.</returns>
        public Task<ErrorOr<IReadOnlyList<Project>>> GetProjectsAsync(QueryParameters queryParameters = null, CancellationToken cancellationToken = default)
        {
            return this.RequestAsync((context, token) => PageReader.ReadAllAsync(context.Client.GetProjectsAsync, queryParameters, token), cancellationToken);
        }

        /// <summary>Reads one project from the current connection.</summary>
        /// <param name="projectId">The project identity.</param>
        /// <param name="cancellationToken">The admission and request cancellation token.</param>
        /// <returns>The project or a session error.</returns>
        public async Task<ErrorOr<Project>> GetProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
        {
            var read = await this.RequestAsync((context, token) => context.Client.GetProjectByIdAsync(projectId, token), cancellationToken).ConfigureAwait(false);

            if (read.IsError && read.FirstError.Metadata?.TryGetValue(SessionErrors.ExceptionKey, out var cause) == true && cause is PsmApiException { StatusCode: HttpStatusCode.NotFound } notFound)
            {
                return SessionErrors.ProjectNotFound(notFound);
            }

            return read;
        }

        /// <summary>Reads all pages on the original connection outside the mutation queue.</summary>
        /// <typeparam name="T">The response record type.</typeparam>
        /// <param name="page">The page callback may await queued model operations on its connection-bound context.</param>
        /// <param name="queryParameters">The first page parameters, read without mutation.</param>
        /// <param name="cancellationToken">The admission and request cancellation token.</param>
        /// <returns>The complete record list or a session error.</returns>
        /// <exception cref="ArgumentNullException">The page request is null.</exception>
        public Task<ErrorOr<IReadOnlyList<T>>> ReadAllAsync<T>(Func<ISessionContext, QueryParameters, CancellationToken, Task<PagedResult<T>>> page,
            QueryParameters queryParameters = null, CancellationToken cancellationToken = default)
        {
            var request = page ?? throw new ArgumentNullException(nameof(page));
            return this.RequestAsync((context, token) => PageReader.ReadAllAsync((parameters, pageToken) => request(context, parameters, pageToken),
                queryParameters ?? new QueryParameters(), token), cancellationToken);
        }

        /// <summary>Retires the connection immediately and returns the native close barrier.</summary>
        /// <param name="cancellationToken">The token checked before closure starts.</param>
        /// <returns>Success after closure, or a session error.</returns>
        public Task<ErrorOr<Success>> CloseAsync(CancellationToken cancellationToken = default)
        {
            return cancellationToken.IsCancellationRequested
                ? Task.FromResult<ErrorOr<Success>>(SessionErrors.Cancelled(new OperationCanceledException(cancellationToken)))
                : this.Retire(false);
        }
    }
}
