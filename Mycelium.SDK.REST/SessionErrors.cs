// ------------------------------------------------------------------------------------------------
//  <copyright file="SessionErrors.cs" company="Starion Group S.A.">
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
    using System.Text.Json;
    using System.Threading;

    using ErrorOr;

    using SysML2.NET.REST.Exceptions;

    /// <summary>
    /// The errors that the session and commit services return instead of throwing. An error caused by an exception carries
    /// it in its metadata under <see cref="ExceptionKey" />, so that the client can log or inspect it.
    /// </summary>
    public static class SessionErrors
    {
        /// <summary>
        /// Classifies a session failure, distinguishing caller cancellation from a timeout.
        /// </summary>
        /// <param name="exception">The original failure.</param>
        /// <param name="cancellationToken">The caller's token.</param>
        /// <returns>The session error retaining its cause.</returns>
        public static Error FromException(Exception exception, CancellationToken cancellationToken) => exception switch
        {
            OperationCanceledException when cancellationToken.IsCancellationRequested => Cancelled(exception),
            RepeatedPageCursorException => Unavailable(exception),
            HttpRequestException or PsmApiException or JsonException or NotSupportedException or OperationCanceledException => Unavailable(exception),
            _ => Failed(exception)
        };

        /// <summary>
        /// The metadata key of the exception that caused an error.
        /// </summary>
        public const string ExceptionKey = "exception";

        /// <summary>
        /// The code of the error returned when no connection is open.
        /// </summary>
        public const string NotOpenCode = "Session.NotOpen";

        /// <summary>
        /// The code of the error returned when the server cannot be reached or does not answer as the API expects.
        /// </summary>
        public const string UnavailableCode = "Session.Unavailable";

        /// <summary>
        /// The code of the error returned when the server does not know the requested project.
        /// </summary>
        public const string ProjectNotFoundCode = "Session.ProjectNotFound";

        /// <summary>
        /// The code of the error returned when the caller cancelled the request.
        /// </summary>
        public const string CancelledCode = "Session.Cancelled";

        /// <summary>
        /// The code of the error returned when the request failed for a reason that is not the server's.
        /// </summary>
        public const string FailedCode = "Session.Failed";

        /// <summary>
        /// The code of the error returned when pending changes cannot form a commit.
        /// </summary>
        public const string InvalidChangeSetCode = "Session.InvalidChangeSet";

        /// <summary>
        /// The code of the error returned when the server rejects a commit.
        /// </summary>
        public const string RejectedCode = "Session.Rejected";

        /// <summary>
        /// The code for work retired by connection closure.
        /// </summary>
        public const string ClosedCode = "Session.Closed";

        /// <summary>
        /// The code for a notification outside the loaded project or branch.
        /// </summary>
        public const string ModelScopeCode = "Model.Scope";

        /// <summary>
        /// The code for a rejected model delta.
        /// </summary>
        public const string InvalidDeltaCode = "Model.InvalidDelta";

        /// <summary>
        /// The code for a superseded model read.
        /// </summary>
        public const string StaleCode = "Model.Stale";

        /// <summary>
        /// Gets the failure for work retired by connection closure.
        /// </summary>
        public static Error Closed => Error.Failure(ClosedCode, "The session connection was closed.");

        /// <summary>
        /// Gets the conflict for a notification outside the loaded branch.
        /// </summary>
        public static Error ModelScope => Error.Conflict(ModelScopeCode, "The notification does not target the loaded session branch.");

        /// <summary>
        /// Creates a validation error for a rejected delta.
        /// </summary>
        /// <param name="exception">The native validation failure.</param>
        /// <returns>The validation error with its cause.</returns>
        public static Error InvalidDelta(Exception exception) => Error.Validation(InvalidDeltaCode, exception.Message, Metadata(exception));

        /// <summary>
        /// Gets the conflict for a read superseded by a change of revision.
        /// </summary>
        public static Error Stale => Error.Conflict(StaleCode, "The loaded revision changed during retrieval. Retry against the current head.");

        /// <summary>
        /// Gets the error returned when a commit has no change set or no pending changes.
        /// </summary>
        public static Error InvalidChangeSet => Error.Validation(InvalidChangeSetCode, "A commit requires a non-empty change set.");

        /// <summary>
        /// Creates a validation error for a payload without a supported request representation.
        /// </summary>
        /// <param name="exception">The mapping failure naming the unsupported payload.</param>
        /// <returns>The invalid change-set error carrying the mapping failure.</returns>
        public static Error UnsupportedPayload(NotSupportedException exception) => Error.Validation(InvalidChangeSetCode, exception.Message, Metadata(exception));

        /// <summary>
        /// Creates the error returned when the server rejects a commit.
        /// </summary>
        /// <param name="message">The reason supplied by the server.</param>
        /// <param name="exception">The exception carrying the rejection.</param>
        /// <returns>The rejection with its server message and original exception.</returns>
        public static Error Rejected(string message, Exception exception) => Error.Validation(RejectedCode, message, Metadata(exception));

        /// <summary>
        /// Gets the error returned when an operation needs an open connection and none is open.
        /// </summary>
        public static Error NotOpen => Error.Failure(NotOpenCode, "No connection to a server is open.");

        /// <summary>
        /// Creates the error returned when the server cannot be reached, answers too late, sends a page that fails, or sends pages
        /// that repeat.
        /// </summary>
        /// <param name="exception">The exception that caused it, or <see langword="null" /> when the server answered but not as the API expects.</param>
        /// <returns>The error.</returns>
        public static Error Unavailable(Exception exception = null) => Error.Failure(UnavailableCode, "Cannot connect to this server", Metadata(exception));

        /// <summary>
        /// Creates the error returned when the server answers that it does not know the requested project.
        /// </summary>
        /// <param name="exception">The exception that carried the answer of the server.</param>
        /// <returns>The error.</returns>
        public static Error ProjectNotFound(Exception exception = null) => Error.NotFound(ProjectNotFoundCode, "The project does not exist on this server.", Metadata(exception));

        /// <summary>
        /// Creates the error returned when the caller cancelled the request.
        /// </summary>
        /// <param name="exception">The cancellation.</param>
        /// <returns>The error.</returns>
        public static Error Cancelled(Exception exception) => Error.Failure(CancelledCode, "The request was cancelled.", Metadata(exception));

        /// <summary>
        /// Creates the error returned when the request failed for a reason that is not the server's.
        /// </summary>
        /// <param name="exception">The failure.</param>
        /// <returns>The error.</returns>
        public static Error Failed(Exception exception) => Error.Unexpected(FailedCode, "The request failed.", Metadata(exception));

        /// <summary>
        /// Puts the exception that caused an error in its metadata.
        /// </summary>
        /// <param name="exception">The exception, or <see langword="null" />.</param>
        /// <returns>The metadata, empty without an exception.</returns>
        private static Dictionary<string, object> Metadata(Exception exception) => exception == null ? [] : new Dictionary<string, object> { [ExceptionKey] = exception };
    }
}
