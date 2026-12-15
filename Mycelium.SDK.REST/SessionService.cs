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
    using System.Net.Http;
    using System.Reactive.Concurrency;
    using System.Reactive.Linq;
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
    /// One reader serializes native mutations. Closure retires the published revision immediately; reads stay on their original connection.
    /// </remarks>
    public sealed partial class SessionService : IModelSessionService, IDisposable, IAsyncDisposable
    {
        /// <summary>The native cursor failure text until SysML2.NET provides a dedicated exception.</summary>
        private const string RepeatedPageMessage = "The server linked a page that it already returned.";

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
            this.operationProcessing = this.pendingOperations.ObserveOn(TaskPoolScheduler.Default).Concat().Subscribe(_ => { },
                () =>
                {
                    this.operationProcessing.Dispose();
                    this.pendingOperations.Dispose();
                    this.shutdownComplete.TrySetResult(true);
                });
        }

        /// <summary>
        /// Gets the address of the server of the open connection, or <see langword="null" /> when no connection is open.
        /// </summary>
        public Uri ServerAddress => this.QueryModel()?.ServerAddress;

        /// <summary>Gets the failure for a request without a live connection.</summary>
        private Error DisconnectedError => this.disposed ? SessionErrors.Failed(new ObjectDisposedException(nameof(SessionService))) : SessionErrors.NotOpen;

        /// <summary>Opens the native client and publishes it only if the connection has not been retired.</summary>
        /// <param name="address">The absolute server address.</param>
        /// <param name="lifetime">The connection being opened.</param>
        /// <param name="token">The linked request token.</param>
        /// <returns>All projects, or a closure error if the attempt was superseded.</returns>
        private async Task<ErrorOr<IReadOnlyList<Project>>> OpenCoreAsync(Uri address, CancellationToken lifetime, CancellationToken token)
        {
            var server = Describe(address);

            if (this.logger.IsEnabled(LogLevel.Debug))
            {
                this.logger.LogDebug("Opening a connection to {Server}", server);
            }

            IReadOnlyList<Project> projects;

            try
            {
                projects = await PageReader.ReadAllAsync((parameters, requestToken) => parameters == null
                    ? this.session.Open(address, requestToken)
                    : this.session.Client.GetProjectsAsync(parameters, requestToken), cancellationToken: token).ConfigureAwait(false);
            }
            catch
            {
                if (this.IsCurrent(lifetime))
                {
                    this.session.Close();
                }

                throw;
            }

            lock (this.admission)
            {
                if (this.connection?.Token != lifetime)
                {
                    return SessionErrors.Closed;
                }

                this.PublishRevision(new ModelRevision(new ConnectionContext(this, this.session.Client, lifetime), address));
            }

            if (this.logger.IsEnabled(LogLevel.Information))
            {
                this.logger.LogInformation("Opened a connection to {Server}, which holds {ProjectCount} projects", server, projects.Count);
            }

            return ErrorOrFactory.From(projects);
        }

        /// <summary>Runs a callback outside the reader on a connection-bound context. Its model operations enter the queue.</summary>
        /// <remarks>A completed command remains successful if the connection retires before its result is returned.</remarks>
        /// <param name="operation">The callback to run.</param>
        /// <param name="cancellationToken">The caller's token.</param>
        /// <returns>Success or a classified session error.</returns>
        /// <exception cref="ArgumentNullException">The operation is null.</exception>
        public Task<ErrorOr<Success>> ExecuteAsync(Func<ISessionContext, CancellationToken, Task> operation, CancellationToken cancellationToken = default)
        {
            var run = operation ?? throw new ArgumentNullException(nameof(operation));

            return this.RequestAsync(async (context, token) =>
            {
                await run(context, token).ConfigureAwait(false);
                return Result.Success;
            }, cancellationToken, true);
        }

        /// <summary>Immediately retires the connection without blocking on native cleanup.</summary>
        public void Close()
        {
            this.Retire(false);
        }

        /// <summary>Closes the native session after active assembly completes.</summary>
        /// <param name="address">The retired server address, if published.</param>
        /// <returns>The completion of native closure.</returns>
        private Task<ErrorOr<Success>> CloseCoreAsync(Uri address)
        {
            try
            {
                this.session.Close();

                if (address != null && this.logger.IsEnabled(LogLevel.Information))
                {
                    this.logger.LogInformation("Closed the connection to {Server}", Describe(address));
                }

                return Task.FromResult<ErrorOr<Success>>(Result.Success);
            }
            catch (Exception exception)
            {
                return Task.FromResult<ErrorOr<Success>>(this.ToError(exception, CancellationToken.None));
            }
        }

        /// <summary>Describes a server without credentials or query parameters.</summary>
        /// <param name="address">The server address.</param>
        /// <returns>The address for logging.</returns>
        private static string Describe(Uri address) => address.GetComponents(UriComponents.SchemeAndServer | UriComponents.Path, UriFormat.UriEscaped);

        /// <summary>Runs a request against its original connection without occupying the mutation queue.</summary>
        /// <typeparam name="T">The type of the response.</typeparam>
        /// <param name="request">The request bound to the captured context.</param>
        /// <param name="caller">The caller's token.</param>
        /// <param name="command">Whether the callback may be executing a command rather than reading a result.</param>
        /// <returns>The command outcome or a read result valid for the original connection.</returns>
        private async Task<ErrorOr<T>> RequestAsync<T>(Func<ConnectionContext, CancellationToken, Task<T>> request, CancellationToken caller, bool command = false)
        {
            var context = this.QueryModel()?.Context;

            if (context == null)
            {
                return this.DisconnectedError;
            }

            using var linked = CancellationTokenSource.CreateLinkedTokenSource(context.Lifetime, caller);

            try
            {
                linked.Token.ThrowIfCancellationRequested();
                var result = await request(context, linked.Token).ConfigureAwait(false);

                if (command || this.QueryModel()?.Context == context)
                {
                    return result;
                }
            }
            catch (Exception exception)
            {
                if (this.QueryModel()?.Context == context || (command && (exception is not OperationCanceledException || caller.IsCancellationRequested)))
                {
                    return this.ToError(exception, caller);
                }
            }

            if (command)
            {
                return SessionErrors.Closed;
            }

            return this.QueryModel() == null ? SessionErrors.NotOpen : SessionErrors.Stale;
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
            if (exception is InvalidOperationException { Message: RepeatedPageMessage })
            {
                return SessionErrors.Unavailable(exception);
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
