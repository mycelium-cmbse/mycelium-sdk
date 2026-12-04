// ------------------------------------------------------------------------------------------------
//  <copyright file="Session.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.DTO
{
    using System;

    /// <summary>
    /// Everything a client needs when it opens a session with the Mycelium Fabric Functional Data Service,
    /// so that the bootstrap is one round trip.
    /// </summary>
    /// <remarks>
    /// The <c>Session</c> of the interface control document is not a class of the Functional Data model, so
    /// it has no generated data transfer object and is written by hand. It lives beside the generated data
    /// transfer objects so that the server that writes it and the client that reads it share one type.
    /// </remarks>
    public sealed class Session
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Session" /> class.
        /// </summary>
        /// <param name="account">The account the request is authenticated as.</param>
        /// <param name="pushAvailable">Whether a push connection can be opened.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="account" /> is <see langword="null" />.</exception>
        public Session(User account, bool pushAvailable)
        {
            this.Account = account ?? throw new ArgumentNullException(nameof(account));
            this.PushAvailable = pushAvailable;
        }

        /// <summary>
        /// Gets the account the request is authenticated as, resolved from the identity the gateway stamped.
        /// </summary>
        public User Account { get; }

        /// <summary>
        /// Gets a value indicating whether a push connection can be opened, rather than leaving a client to
        /// infer it from a failure.
        /// </summary>
        public bool PushAvailable { get; }
    }
}
