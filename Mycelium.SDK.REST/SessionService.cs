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
    public sealed class SessionService : ISessionService, IDisposable, IAsyncDisposable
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
        /// The only reader of native lifecycle and model operations.
        /// </summary>
        private readonly OperationQueue queue;

        /// <summary>
        /// The connection and revision, always replaced together.
        /// </summary>
        private SessionState state = SessionState.Closed;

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
            this.queue = new OperationQueue();
        }

        /// <summary>
        /// Gets one consistent snapshot without waiting for the reader.
        /// </summary>
        internal SessionState State => Volatile.Read(ref this.state);

        /// <summary>
        /// Gets the connected server address, or null while opening or disconnected.
        /// </summary>
        public Uri ServerAddress => this.State.ServerAddress;

        /// <summary>
        /// Gets the last synchronized project and commit, or null when no commit is loaded.
        /// </summary>
        public (Guid ProjectId, Guid CommitId)? CurrentCommit => this.State.Commit;

        /// <summary>
        /// Retires the previous connection and queues opening on the native reader.
        /// </summary>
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

            SessionState opening = null;
            SessionState retired = null;
            var work = this.queue.Admit(() =>
            {
                if (this.State == SessionState.Disposed)
                {
                    return Task.FromResult<ErrorOr<IReadOnlyList<Project>>>(SessionState.Disposed.DisconnectedError);
                }

                opening = SessionState.Opening();
                retired = this.ReplaceConnection(opening);
                return this.RunAsync(opening, token => this.OpenCoreAsync(address, opening, token), cancellationToken);
            });

            retired?.Cancel(this.logger);
            return this.CompleteOpeningAsync(opening, work);
        }

        /// <summary>
        /// Reads the projects of the current connection without queuing a mutation.
        /// </summary>
        /// <param name="queryParameters">The first page parameters, read without mutation.</param>
        /// <param name="cancellationToken">The admission and request cancellation token.</param>
        /// <returns>The project list or a session error.</returns>
        public Task<ErrorOr<IReadOnlyList<Project>>> GetProjectsAsync(QueryParameters queryParameters = null, CancellationToken cancellationToken = default)
        {
            return this.RequestAsync((context, token) => PageReader.ReadAllAsync(
                (parameters, pageToken) => context.Client.GetProjectsAsync(parameters, cancellationToken: pageToken), queryParameters, token), cancellationToken);
        }

        /// <summary>
        /// Reads one project from the current connection.
        /// </summary>
        /// <param name="projectId">The project identity.</param>
        /// <param name="cancellationToken">The admission and request cancellation token.</param>
        /// <returns>The project or a session error.</returns>
        public async Task<ErrorOr<Project>> GetProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
        {
            var read = await this.RequestAsync((context, token) => context.Client.GetProjectByIdAsync(projectId, cancellationToken: token), cancellationToken).ConfigureAwait(false);

            if (read.IsError && read.FirstError.TryGetException<PsmApiException>(out var notFound) && notFound.StatusCode == HttpStatusCode.NotFound)
            {
                return SessionErrors.ProjectNotFound(notFound);
            }

            return read;
        }

        /// <summary>
        /// Reads all pages on the original connection outside the mutation queue.
        /// </summary>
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

        /// <summary>
        /// Runs a callback outside the reader on a connection-bound context. Its model operations enter the queue.
        /// </summary>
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

        /// <summary>
        /// Runs a mutation on the session reader, publishing each native revision before its call returns.
        /// </summary>
        /// <typeparam name="T">The result of the mutation.</typeparam>
        /// <param name="mutation">A callback that uses only the supplied context for model work.</param>
        /// <param name="cancellationToken">The caller's admission and retrieval token.</param>
        /// <returns>The callback result or a classified session error.</returns>
        /// <exception cref="ArgumentNullException">The mutation is null.</exception>
        /// <remarks>Await context operations sequentially. Do not retain the context or wait for other queued work from this callback.</remarks>
        public Task<ErrorOr<T>> MutateAsync<T>(Func<ISessionContext, CancellationToken, Task<ErrorOr<T>>> mutation, CancellationToken cancellationToken = default)
        {
            var run = mutation ?? throw new ArgumentNullException(nameof(mutation));
            var current = this.State;

            if (!current.Lifetime.CanBeCanceled)
            {
                return Task.FromResult<ErrorOr<T>>(current.DisconnectedError);
            }

            return this.RunAsync<T>(current, token =>
            {
                var active = this.State;
                if (active.Lifetime != current.Lifetime)
                {
                    return Task.FromResult<ErrorOr<T>>(SessionErrors.Closed);
                }

                return active.Context == null
                    ? Task.FromResult<ErrorOr<T>>(SessionErrors.NotOpen)
                    : active.Context.OnReaderAsync(run, token);
            }, cancellationToken);
        }

        /// <summary>
        /// Retires the connection immediately and schedules native closure behind active model work.
        /// </summary>
        public void Close() => this.Retire(false);

        /// <summary>
        /// Stops admission and retires the connection without blocking a subscriber.
        /// </summary>
        public void Dispose() => this.Retire(true);

        /// <summary>
        /// Retires the connection and waits for the reader to drain.
        /// </summary>
        /// <returns>Completion of all previously admitted work and native cleanup.</returns>
        public ValueTask DisposeAsync()
        {
            this.Dispose();
            return this.queue.DisposeAsync();
        }

        /// <summary>
        /// Atomically withdraws the published connection and reserves its cleanup before any subsequent opening.
        /// </summary>
        /// <param name="dispose">Whether the transition is permanent.</param>
        private void Retire(bool dispose)
        {
            var retired = this.queue.Admit(() =>
            {
                if (this.State == SessionState.Disposed)
                {
                    return null;
                }

                var previous = this.ReplaceConnection(dispose ? SessionState.Disposed : SessionState.Closed);
                if (dispose)
                {
                    this.queue.Stop();
                }

                return previous;
            });

            retired?.Cancel(this.logger);
        }

        /// <summary>
        /// Exchanges the lifetime during admission. Cancellation happens outside admission.
        /// </summary>
        /// <param name="next">The next opening or disconnected state.</param>
        /// <returns>The state whose cancellation source the caller now owns.</returns>
        private SessionState ReplaceConnection(SessionState next)
        {
            var previous = Interlocked.Exchange(ref this.state, next);
            if (previous.Context != null)
            {
                _ = this.queue.EnqueueAsync(_ => Task.FromResult(this.CloseNative(previous.ServerAddress)), CancellationToken.None);
            }

            return previous;
        }

        /// <summary>
        /// Retires an unsuccessful opening after error classification, including cancellation before the reader starts.
        /// </summary>
        /// <param name="opening">The reserved opening, or null if the service was already disposed.</param>
        /// <param name="work">The classified result of the opening attempt.</param>
        /// <returns>The original result, without replacing a newer connection or a terminal state.</returns>
        private async Task<ErrorOr<IReadOnlyList<Project>>> CompleteOpeningAsync(SessionState opening, Task<ErrorOr<IReadOnlyList<Project>>> work)
        {
            var result = await work.ConfigureAwait(false);

            if (result.IsError && opening != null)
            {
                var failed = this.queue.Admit(() => this.State == opening ? this.ReplaceConnection(SessionState.Closed) : null);
                failed?.Cancel(this.logger);
            }

            return result;
        }

        /// <summary>
        /// Opens the native client and publishes it only if the connection has not been retired.
        /// </summary>
        /// <param name="address">The absolute server address.</param>
        /// <param name="opening">The connection being opened.</param>
        /// <param name="token">The linked request token.</param>
        /// <returns>All projects, or a closure error if the attempt was superseded.</returns>
        private async Task<ErrorOr<IReadOnlyList<Project>>> OpenCoreAsync(Uri address, SessionState opening, CancellationToken token)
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
                    : this.session.Client.GetProjectsAsync(parameters, cancellationToken: requestToken), cancellationToken: token).ConfigureAwait(false);
            }
            catch
            {
                this.CloseNative(null);
                throw;
            }

            var context = new ConnectionContext(this, this.session, opening.Lifetime);
            if (Interlocked.CompareExchange(ref this.state, opening.Opened(context, address), opening) != opening)
            {
                this.CloseNative(null);
                return SessionErrors.Closed;
            }

            if (this.logger.IsEnabled(LogLevel.Information))
            {
                this.logger.LogInformation("Opened a connection to {Server}, which holds {ProjectCount} projects", server, projects.Count);
            }

            return projects.ToErrorOr();
        }

        /// <summary>
        /// Closes the native session after active assembly completes.
        /// </summary>
        /// <param name="address">The retired server address, if published.</param>
        /// <returns>The completion of native closure.</returns>
        private ErrorOr<Success> CloseNative(Uri address)
        {
            try
            {
                this.session.Close();

                if (address != null && this.logger.IsEnabled(LogLevel.Information))
                {
                    this.logger.LogInformation("Closed the connection to {Server}", Describe(address));
                }

                return Result.Success;
            }
            catch (Exception exception)
            {
                return this.ToError(exception, CancellationToken.None);
            }
        }

        /// <summary>
        /// Describes a server without credentials or query parameters.
        /// </summary>
        /// <param name="address">The server address.</param>
        /// <returns>The address for logging.</returns>
        private static string Describe(Uri address) => address.GetComponents(UriComponents.SchemeAndServer | UriComponents.Path, UriFormat.UriEscaped);

        /// <summary>
        /// Runs a request against its original connection without occupying the mutation queue.
        /// </summary>
        /// <typeparam name="T">The type of the response.</typeparam>
        /// <param name="request">The request bound to the captured context.</param>
        /// <param name="caller">The caller's token.</param>
        /// <param name="command">Whether the callback may be executing a command rather than reading a result.</param>
        /// <returns>The command outcome or a read result valid for the original connection.</returns>
        private async Task<ErrorOr<T>> RequestAsync<T>(Func<ConnectionContext, CancellationToken, Task<T>> request, CancellationToken caller, bool command = false)
        {
            var current = this.State;
            var context = current.Context;

            if (context == null)
            {
                return current.DisconnectedError;
            }

            CancellationToken requestToken = default;

            try
            {
                using var linked = CancellationTokenSource.CreateLinkedTokenSource(context.Lifetime, caller);
                requestToken = linked.Token;
                requestToken.ThrowIfCancellationRequested();
                var result = await request(context, requestToken).ConfigureAwait(false);

                if (command || this.State.Context == context)
                {
                    return result;
                }
            }
            catch (Exception exception)
            {
                if (this.State.Context == context || (command && !IsRetirement(exception, context.Lifetime, requestToken, caller)))
                {
                    return this.ToError(exception, caller);
                }
            }

            if (command)
            {
                return SessionErrors.Closed;
            }

            return this.State.Context == null ? SessionErrors.NotOpen : SessionErrors.Stale;
        }

        /// <summary>
        /// Recognizes cancellation by the retired connection, not an independent timeout or a failure inside the command.
        /// </summary>
        /// <param name="exception">The failure observed after retirement.</param>
        /// <param name="lifetime">The retired connection token.</param>
        /// <param name="requestToken">The linked token, or the default token if linking failed.</param>
        /// <param name="caller">The original caller token.</param>
        /// <returns>Whether retirement prevented linking or cancelled the command.</returns>
        private static bool IsRetirement(Exception exception, CancellationToken lifetime, CancellationToken requestToken, CancellationToken caller)
        {
            return exception switch
            {
                ObjectDisposedException => !requestToken.CanBeCanceled && lifetime.IsCancellationRequested,
                OperationCanceledException cancelled => !caller.IsCancellationRequested &&
                    (cancelled.CancellationToken == lifetime || cancelled.CancellationToken == requestToken),
                _ => false
            };
        }

        /// <summary>
        /// Runs work only on its original connection, mapping retirement separately from caller cancellation.
        /// </summary>
        /// <typeparam name="T">The result type.</typeparam>
        /// <param name="current">The admitted lifetime.</param>
        /// <param name="work">The operation to execute.</param>
        /// <param name="caller">The caller's cancellation token.</param>
        /// <returns>The result or classified failure.</returns>
        private async Task<ErrorOr<T>> RunAsync<T>(SessionState current, Func<CancellationToken, Task<ErrorOr<T>>> work, CancellationToken caller)
        {
            try
            {
                return await this.EnqueueAsync(work, current.Lifetime, caller).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                return this.State.Lifetime == current.Lifetime ? this.ToError(exception, caller) : SessionErrors.Closed;
            }
        }

        /// <summary>
        /// Checks the connection again at execution, even if cancellation callbacks have not yet run.
        /// </summary>
        /// <typeparam name="T">The result type.</typeparam>
        /// <param name="work">The work to run on the reader.</param>
        /// <param name="lifetime">The pinned connection lifetime.</param>
        /// <param name="caller">The caller's token.</param>
        /// <returns>The queued result.</returns>
        internal Task<T> EnqueueAsync<T>(Func<CancellationToken, Task<T>> work, CancellationToken lifetime, CancellationToken caller)
        {
            return this.queue.Admit(() =>
            {
                if (this.State.Lifetime != lifetime)
                {
                    throw new OperationCanceledException(lifetime);
                }

                return this.queue.EnqueueAsync(token =>
                {
                    if (this.State.Lifetime != lifetime)
                    {
                        throw new OperationCanceledException(lifetime);
                    }

                    return work(token);
                }, lifetime, caller);
            });
        }

        /// <summary>
        /// Publishes only if the exact starting revision is still current.
        /// </summary>
        /// <param name="revision">The revision before the native call.</param>
        internal void Publish(SessionState revision)
        {
            if (this.State == revision)
            {
                Interlocked.CompareExchange(ref this.state, revision.Snapshot(this.session), revision);
            }
        }

        /// <summary>
        /// Logs the classified outcome without changing its exception metadata.
        /// </summary>
        /// <param name="exception">The original failure.</param>
        /// <param name="cancellationToken">The caller's token.</param>
        /// <returns>The session error.</returns>
        private Error ToError(Exception exception, CancellationToken cancellationToken)
        {
            var error = SessionErrors.FromException(exception, cancellationToken);

            if (error.Code == SessionErrors.CancelledCode)
            {
                if (this.logger.IsEnabled(LogLevel.Debug))
                {
                    this.logger.LogDebug("A request to the model server was cancelled by its caller");
                }
            }
            else if (this.logger.IsEnabled(LogLevel.Warning))
            {
                this.logger.LogWarning(exception, "A request to the model server failed: {ErrorCode}", error.Code);
            }

            return error;
        }
    }
}
