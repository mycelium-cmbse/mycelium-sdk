// ------------------------------------------------------------------------------------------------
//  <copyright file="CommitService.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.REST
{
    using System;
    using System.Net;
    using System.Threading;
    using System.Threading.Tasks;

    using ErrorOr;

    using SysML2.NET.PSM.DTO;
    using SysML2.NET.REST.Exceptions;

    /// <summary>
    /// Submits pending changes through the session without owning or applying the local model.
    /// </summary>
    public sealed class CommitService : ICommitService
    {
        /// <summary>
        /// The owner of the connection and request failure mapping.
        /// </summary>
        private readonly ISessionService session;

        /// <summary>
        /// Initializes a new instance of the <see cref="CommitService" /> class.
        /// </summary>
        /// <param name="session">The session through which commits are submitted.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="session" /> is null.</exception>
        public CommitService(ISessionService session)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
        }

        /// <summary>
        /// Submits one commit without changing the pending set or applying the result locally.
        /// </summary>
        /// <remarks>
        /// Once submitted, the request uses the caller's token so session closure cannot discard a confirmed response.
        /// A lost response does not prove that the server rejected the write. Check the branch before retrying.
        /// </remarks>
        /// <param name="projectId">The project to commit to.</param>
        /// <param name="branchId">The branch to commit to.</param>
        /// <param name="changes">The caller-owned changes, which must not be modified during submission.</param>
        /// <param name="description">The description of the commit.</param>
        /// <param name="cancellationToken">The token that cancels submission.</param>
        /// <returns>The server's commit, or the validation, rejection or session error.</returns>
        public async Task<ErrorOr<Commit>> CommitAsync(Guid projectId, Guid branchId, ChangeSet changes, string description, CancellationToken cancellationToken = default)
        {
            if (changes == null || changes.IsEmpty)
            {
                return SessionErrors.InvalidChangeSet;
            }

            CommitRequest request;

            try
            {
                request = new CommitRequest { Change = changes.ToRequest(), Description = description };
            }
            catch (NotSupportedException exception)
            {
                return SessionErrors.UnsupportedPayload(exception);
            }

            Commit commit = null;
            var submitted = await this.session.ExecuteAsync(async (context, token) =>
            {
                token.ThrowIfCancellationRequested();

                // Retiring the session must not cancel the response to a non-idempotent POST.
                commit = await context.Client.PostCommitByProjectAsync(projectId, request, branchId, cancellationToken);
            }, cancellationToken);

            if (submitted.IsError)
            {
                if (submitted.FirstError.Metadata?.TryGetValue(SessionErrors.ExceptionKey, out var cause) == true && cause is PsmApiException rejection
                    && rejection.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict or HttpStatusCode.PreconditionFailed or HttpStatusCode.UnprocessableEntity)
                {
                    var message = string.IsNullOrWhiteSpace(rejection.Error?.Description) ? rejection.Message : rejection.Error.Description;
                    return SessionErrors.Rejected(message, rejection);
                }

                return submitted.Errors;
            }

            return commit == null ? SessionErrors.Unavailable() : commit;
        }
    }
}
