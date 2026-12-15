// ------------------------------------------------------------------------------------------------
//  <copyright file="IModelSessionService.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.REST
{
    using System.Threading;
    using System.Threading.Tasks;

    using ErrorOr;

    using SySML2.NET.REST;

    /// <summary>Adds a serialized view of the native model revision to the session without changing the shipped connection interface.</summary>
    /// <remarks>
    /// Resolve ISessionService, ISessionContext and notification consumers to the same instance; hosts project its branch instead of storing another writable target.
    /// Native context operations can throw; use ExecuteAsync for ErrorOr results. Only ApplyAsync publishes transport notifications.
    /// </remarks>
    public interface IModelSessionService : ISessionService, ISessionContext, IModelChangeNotifierService
    {
        /// <summary>Gets the loaded branch target, or null when no branch model is loaded.</summary>
        /// <remarks>The target retains its identity while the local head advances.</remarks>
        SessionBranch ActiveBranch { get; }

        /// <summary>Queues closure after prior operations and returns its completion.</summary>
        /// <param name="cancellationToken">The token checked before closure starts.</param>
        /// <returns>Success after closure, or a session error.</returns>
        Task<ErrorOr<Success>> CloseAsync(CancellationToken cancellationToken = default);
    }
}
