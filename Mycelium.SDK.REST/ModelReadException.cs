// ------------------------------------------------------------------------------------------------
//  <copyright file="ModelReadException.cs" company="Starion Group S.A.">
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

    /// <summary>Carries a classified paging failure through the native Task-only model-loading contract.</summary>
    public sealed class ModelReadException : Exception
    {
        /// <summary>Gets the original session error, including its request exception when available.</summary>
        public Error Error { get; }

        /// <summary>Preserves a model read failure for direct callers and the ExecuteAsync error boundary.</summary>
        /// <param name="error">The classified request failure.</param>
        public ModelReadException(Error error) : base(error.Description)
        {
            this.Error = error;
        }
    }
}
