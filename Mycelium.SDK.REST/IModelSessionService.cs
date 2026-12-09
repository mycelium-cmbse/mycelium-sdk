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
    using SySML2.NET.REST;

    /// <summary>Adds model revision ownership to the session without changing the shipped connection interface.</summary>
    /// <remarks>
    /// Resolve ISessionService, ISessionContext and notification consumers to the same instance; hosts project its branch instead of storing another writable target.
    /// Native Task-only loaders throw and can be called through ExecuteAsync for ErrorOr results.
    /// </remarks>
    public interface IModelSessionService : ISessionService, ISessionContext, IModelChangeNotifierService
    {
        /// <summary>Gets the loaded branch target, or null when no branch model is loaded.</summary>
        /// <remarks>The target retains its identity while the local head advances.</remarks>
        SessionBranch ActiveBranch { get; }
    }
}
