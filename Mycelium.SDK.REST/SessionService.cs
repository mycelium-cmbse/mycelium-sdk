// ------------------------------------------------------------------------------------------------
//  <copyright file="SessionService.cs" company="Starion Group S.A.">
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
    using System.Net.Http;
    using System.Reactive.Linq;
    using System.Reactive.Subjects;
    using System.Reactive.Concurrency;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;

    using ErrorOr;

    using Microsoft.Extensions.Logging;

    using SysML2.NET.PSM;
    using SysML2.NET.REST.Exceptions;

    using SySML2.NET.REST;

    using Project = SysML2.NET.PSM.DTO.Project;

    /// <summary>
    /// Holds the connection to a server through the session of the SysML2.NET REST client. A server that cannot be reached,
    /// answers late or not as the API expects, a cancelled request and any other failure come back as a
    /// <see cref="SessionErrors" /> error that carries the exception, instead of being thrown.
    /// </summary>
    /// <remarks>
    /// The service opens the address it is given: a host that lets users type the address decides which servers it may reach.
    /// The time a server has to answer is the timeout of the <see cref="HttpClient" /> the host registers under the name of the session.
    /// Model and connection changes are processed one at a time in admission order; metadata reads see the last published revision.
    /// </remarks>
    public sealed partial class SessionService : IModelSessionService, IDisposable, IAsyncDisposable
    {
        /// <summary>
        /// The session of the SysML2.NET REST client, which only this service opens and closes.
        /// </summary>
        private readonly ISession session;

        /// <summary>
        /// The logger of the connection and of its requests.
        /// </summary>
        private readonly ILogger<SessionService> logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="SessionService" /> class.
        /// </summary>
        /// <param name="session">The session of the SysML2.NET REST client.</param>
        /// <param name="logger">The logger of the connection and of its requests.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null" />.</exception>
        public SessionService(ISession session, ILogger<SessionService> logger)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.operationWriter = Subject.Synchronize(this.pendingOperations);
            this.operationProcessing = this.operationWriter.ObserveOn(TaskPoolScheduler.Default).Concat().Subscribe(_ => { },
                () =>
                {
                    this.operationProcessing.Dispose();
                    this.pendingOperations.Dispose();
                    this.shutdownComplete.TrySetResult(true);
                });
            this.Applied = Observable.FromEvent<ModelChangeNotification>(handler => this.modelChangeApplied += handler, handler => this.modelChangeApplied -= handler)
                .Where(this.IsAppliedModelCurrent);
        }

        /// <summary>
        /// Gets the address of the server of the open connection, or <see langword="null" /> when no connection is open.
        /// </summary>
        public Uri ServerAddress => this.QueryModel()?.ServerAddress;

        /// <summary>
        /// Opens a connection to a server, replacing any open one, and reads every page of its projects. The open connection is
        /// dropped as soon as the attempt starts, so a failed or cancelled attempt leaves none.
        /// </summary>
        /// <param name="serverAddress">The absolute address of the server.</param>
        /// <param name="cancellationToken">The token that cancels the request.</param>
        /// <returns>The projects of the server, or the error that tells why the connection is not open.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="serverAddress" /> is <see langword="null" />.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="serverAddress" /> is not absolute.</exception>
        private async Task<ErrorOr<IReadOnlyList<Project>>> OpenCoreAsync(Uri serverAddress, CancellationToken cancellationToken)
        {
            var address = serverAddress;

            this.PublishRevision(null);
            this.appliedCommits.Clear();

            var server = Describe(address);

            if (this.logger.IsEnabled(LogLevel.Debug))
            {
                this.logger.LogDebug("Opening a connection to {Server}", server);
            }

            var read = await this.ReadPagesAsync(token => this.session.Open(address, token), (parameters, token) => this.session.Client.GetProjectsAsync(parameters, token), null, cancellationToken);

            if (read.IsError)
            {
                this.session.Close();

                if (this.logger.IsEnabled(LogLevel.Warning))
                {
                    this.logger.LogWarning("The connection to {Server} could not be opened: {ErrorCode}", server, read.FirstError.Code);
                }

                return read.Errors;
            }

            this.PublishRevision(new ModelRevision(this.session.Client, address));

            if (this.logger.IsEnabled(LogLevel.Information))
            {
                this.logger.LogInformation("Opened a connection to {Server}, which holds {ProjectCount} projects", server, read.Value.Count);
            }

            return read;
        }

        /// <summary>
        /// Reads every page of the projects of the open connection. A read that fails keeps the connection open.
        /// </summary>
        /// <param name="queryParameters">The query parameters of the first page, such as its size, or <see langword="null" />; they are not changed.</param>
        /// <param name="cancellationToken">The token that cancels the request.</param>
        /// <returns>The projects, <see cref="SessionErrors.NotOpen" /> without an open connection, or the error that tells why they cannot be read.</returns>
        private Task<ErrorOr<IReadOnlyList<Project>>> GetProjectsCoreAsync(QueryParameters queryParameters, CancellationToken cancellationToken)
        {
            if (!this.IsOpen)
            {
                return Task.FromResult<ErrorOr<IReadOnlyList<Project>>>(SessionErrors.NotOpen);
            }

            return this.ReadPagesAsync(token => this.session.Client.GetProjectsAsync(queryParameters, token), (parameters, token) => this.session.Client.GetProjectsAsync(parameters, token), queryParameters, cancellationToken);
        }

        /// <summary>
        /// Reads one project of the open connection from the server.
        /// </summary>
        /// <param name="projectId">The identifier of the project.</param>
        /// <param name="cancellationToken">The token that cancels the request.</param>
        /// <returns>The project, <see cref="SessionErrors.ProjectNotFound" /> when the server does not know it, <see cref="SessionErrors.NotOpen" /> without an open connection, or the error that tells why it cannot be read.</returns>
        private async Task<ErrorOr<Project>> GetProjectCoreAsync(Guid projectId, CancellationToken cancellationToken)
        {
            if (!this.IsOpen)
            {
                return SessionErrors.NotOpen;
            }

            var read = await this.RequestAsync(token => this.session.Client.GetProjectByIdAsync(projectId, token), cancellationToken);

            if (read.IsError && read.FirstError.Metadata?.TryGetValue(SessionErrors.ExceptionKey, out var cause) == true && cause is PsmApiException { StatusCode: HttpStatusCode.NotFound } notFound)
            {
                return SessionErrors.ProjectNotFound(notFound);
            }

            return read;
        }

        /// <summary>
        /// Runs an operation on the context of the open session, such as loading a commit, which cannot open or close the session.
        /// </summary>
        /// <remarks>The callback is an orchestration boundary; model loads on its context enter the same queue and may be awaited without nesting queue work.</remarks>
        /// <param name="operation">The operation, which receives the context of the session and the token that cancels it.</param>
        /// <param name="cancellationToken">The token that cancels the operation.</param>
        /// <returns>Success, <see cref="SessionErrors.NotOpen" /> without an open connection, or the error that tells why the operation failed.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="operation" /> is <see langword="null" />.</exception>
        public async Task<ErrorOr<Success>> ExecuteAsync(Func<ISessionContext, CancellationToken, Task> operation, CancellationToken cancellationToken = default)
        {
            var run = operation ?? throw new ArgumentNullException(nameof(operation));

            if (!this.IsOpen)
            {
                return SessionErrors.NotOpen;
            }

            async Task<Success> RunAsync(CancellationToken token)
            {
                await run(this, token);
                return Result.Success;
            }

            return await this.RequestAsync(RunAsync, cancellationToken);
        }

        /// <summary>
        /// Reads every page of a list of the open connection, following the cursor of each page.
        /// </summary>
        /// <typeparam name="T">The type of the records of the list.</typeparam>
        /// <param name="page">The request of one page, which receives the context of the session, the query parameters of the page and the token that cancels it.</param>
        /// <param name="queryParameters">The query parameters of the first page, such as its size, or <see langword="null" />; they are not changed.</param>
        /// <param name="cancellationToken">The token that cancels the request.</param>
        /// <returns>The records of every page, <see cref="SessionErrors.NotOpen" /> without an open connection, or the error that tells why they cannot be read.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="page" /> is <see langword="null" />.</exception>
        private Task<ErrorOr<IReadOnlyList<T>>> ReadAllCoreAsync<T>(Func<ISessionContext, QueryParameters, CancellationToken, Task<PagedResult<T>>> page,
            QueryParameters queryParameters = null, CancellationToken cancellationToken = default)
        {
            var request = page;

            if (!this.IsOpen)
            {
                return Task.FromResult<ErrorOr<IReadOnlyList<T>>>(SessionErrors.NotOpen);
            }

            return this.ReadPagesAsync(token => request(this, queryParameters ?? new QueryParameters(), token),
                (parameters, token) => request(this, parameters, token), queryParameters, cancellationToken);
        }

        /// <summary>
        /// Queues closure after admitted operations without blocking a notification subscriber.
        /// </summary>
        /// <remarks>Use CloseAsync to await connection closure and model release.</remarks>
        public void Close()
        {
            this.CloseAsync();
        }

        /// <summary>Closes the connection on the processing loop and clears its published revision.</summary>
        private void CloseCore()
        {
            var server = this.ServerAddress is { } address ? Describe(address) : null;
            this.PublishRevision(null);
            this.appliedCommits.Clear();
            this.session.Close();

            if (server != null && this.logger.IsEnabled(LogLevel.Information))
            {
                this.logger.LogInformation("Closed the connection to {Server}", server);
            }
        }


        /// <summary>
        /// Gets a value indicating whether a connection is open and its client is still there.
        /// </summary>
        private bool IsOpen => this.QueryModel() is { ServerAddress: not null, Client: not null };

        /// <summary>
        /// Describes the address of a server for the log, without the user information and query it may carry.
        /// </summary>
        /// <param name="address">The absolute address of the server.</param>
        /// <returns>The scheme, host, port and path of the address.</returns>
        private static string Describe(Uri address) => address.GetComponents(UriComponents.SchemeAndServer | UriComponents.Path, UriFormat.UriEscaped);

        /// <summary>
        /// Reads the first page, then the next ones by following the cursor of the page before, with the page size the caller
        /// asked for. A cursor that repeats gives <see cref="SessionErrors.Unavailable" />.
        /// </summary>
        /// <typeparam name="T">The type of the records.</typeparam>
        /// <param name="firstPage">The request of the first page.</param>
        /// <param name="nextPage">The request of a next page, which receives its query parameters.</param>
        /// <param name="queryParameters">The query parameters of the caller, read and never changed, or <see langword="null" />.</param>
        /// <param name="cancellationToken">The token that cancels the request.</param>
        /// <returns>The records of every page, or the error of the first page that failed.</returns>
        private async Task<ErrorOr<IReadOnlyList<T>>> ReadPagesAsync<T>(Func<CancellationToken, Task<PagedResult<T>>> firstPage, Func<QueryParameters, CancellationToken, Task<PagedResult<T>>> nextPage, QueryParameters queryParameters, CancellationToken cancellationToken)
        {
            var page = await this.RequestAsync(firstPage, cancellationToken);
            var records = new List<T>();
            var readCursors = new HashSet<string>(StringComparer.Ordinal);

            while (!page.IsError)
            {
                records.AddRange(page.Value.Records ?? []);

                if (page.Value.Next is not { } cursor)
                {
                    if (this.logger.IsEnabled(LogLevel.Debug))
                    {
                        this.logger.LogDebug("Read {RecordCount} {RecordType} records over {PageCount} pages", records.Count, typeof(T).Name, readCursors.Count + 1);
                    }

                    return records;
                }

                if (!readCursors.Add(cursor.Token))
                {
                    if (this.logger.IsEnabled(LogLevel.Warning))
                    {
                        this.logger.LogWarning("The model server returned the cursor of an already read page of {RecordType} records; reading stopped", typeof(T).Name);
                    }

                    return SessionErrors.Unavailable();
                }

                var parameters = new QueryParameters { PageSize = queryParameters?.PageSize ?? 0, PageAfter = cursor };
                page = await this.RequestAsync(token => nextPage(parameters, token), cancellationToken);
            }

            return page.Errors;
        }

        /// <summary>
        /// Sends one request, and turns every failure into an error that carries the exception.
        /// </summary>
        /// <typeparam name="T">The type of the answer.</typeparam>
        /// <param name="request">The request, which receives the token that cancels it.</param>
        /// <param name="cancellationToken">The token of the caller.</param>
        /// <returns>The answer, or the error.</returns>
        private async Task<ErrorOr<T>> RequestAsync<T>(Func<CancellationToken, Task<T>> request, CancellationToken cancellationToken)
        {
            try
            {
                return await request(cancellationToken);
            }
            catch (Exception exception)
            {
                return this.ToError(exception, cancellationToken);
            }
        }

        /// <summary>
        /// Turns a failed request into its error: the caller's cancellation, a server that cannot be reached, answers too late or
        /// not as the API expects, or another failure. The exception, logged for diagnosis, may name the host or carry the text of the server.
        /// </summary>
        /// <param name="exception">The failure.</param>
        /// <param name="cancellationToken">The token of the caller.</param>
        /// <returns>The error, carrying the exception.</returns>
        private Error ToError(Exception exception, CancellationToken cancellationToken)
        {
            if (exception is ModelReadException read)
            {
                return read.Error;
            }

            if (exception is OperationCanceledException && cancellationToken.IsCancellationRequested)
            {
                if (this.logger.IsEnabled(LogLevel.Debug))
                {
                    this.logger.LogDebug("A request to the model server was cancelled by its caller");
                }

                return SessionErrors.Cancelled(exception);
            }

            var error = exception switch
            {
                HttpRequestException or PsmApiException or JsonException or NotSupportedException or OperationCanceledException => SessionErrors.Unavailable(exception),
                _ => SessionErrors.Failed(exception)
            };

            if (this.logger.IsEnabled(LogLevel.Warning))
            {
                this.logger.LogWarning(exception, "A request to the model server failed: {ErrorCode}", error.Code);
            }

            return error;
        }
    }
}
