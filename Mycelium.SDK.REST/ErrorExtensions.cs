// ------------------------------------------------------------------------------------------------
//  <copyright file="ErrorExtensions.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.REST
{
    using System;

    using ErrorOr;

    /// <summary>
    /// Retrieves the original exception from a session error.
    /// </summary>
    public static class ErrorExtensions
    {
        /// <param name="error">The session error.</param>
        extension(Error error)
        {
            /// <summary>
            /// Tries to retrieve the cause when it has the requested type.
            /// </summary>
            /// <typeparam name="TException">The exception type to match.</typeparam>
            /// <param name="exception">The original exception, or null when absent or of another type.</param>
            /// <returns>Whether a matching exception was found.</returns>
            public bool TryGetException<TException>(out TException exception) where TException : Exception
            {
                exception = error.Metadata?.TryGetValue(SessionErrors.ExceptionKey, out var cause) == true ? cause as TException : null;
                return exception != null;
            }
        }
    }
}
