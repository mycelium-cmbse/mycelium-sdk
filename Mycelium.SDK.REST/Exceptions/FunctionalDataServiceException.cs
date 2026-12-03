// ------------------------------------------------------------------------------------------------
//  <copyright file="FunctionalDataServiceException.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.REST.Exceptions
{
    using System;
    using System.Net;

    /// <summary>
    /// The exception thrown when the Mycelium Fabric Functional Data Service answers a request with a status
    /// code that is not a success.
    /// </summary>
    public class FunctionalDataServiceException : Exception
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="FunctionalDataServiceException" /> class.
        /// </summary>
        /// <param name="statusCode">The status code the server answered with.</param>
        /// <param name="errorDescription">
        /// The description of the <c>Error</c> the server answered with, or <see langword="null" /> when the
        /// response carried none.
        /// </param>
        public FunctionalDataServiceException(HttpStatusCode statusCode, string errorDescription)
            : base(string.IsNullOrWhiteSpace(errorDescription) ? $"The server responded with status code {(int)statusCode} ({statusCode})" : errorDescription)
        {
            this.StatusCode = statusCode;
            this.ErrorDescription = errorDescription;
        }

        /// <summary>
        /// Gets the status code the server answered with.
        /// </summary>
        public HttpStatusCode StatusCode { get; }

        /// <summary>
        /// Gets the description of the <c>Error</c> the server answered with, or <see langword="null" /> when
        /// the response was not an <c>Error</c>.
        /// </summary>
        public string ErrorDescription { get; }
    }
}
