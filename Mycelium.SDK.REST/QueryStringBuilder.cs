// ------------------------------------------------------------------------------------------------
//  <copyright file="QueryStringBuilder.cs" company="Starion Group S.A.">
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

    /// <summary>
    /// Builds the query string of a request of the generated client.
    /// </summary>
    /// <remarks>
    /// Only the parameter types the interface control document declares are accepted, so a parameter of
    /// another type in a future export is a compile error of the generated client rather than a value sent
    /// in an unspecified format.
    /// </remarks>
    internal sealed class QueryStringBuilder
    {
        /// <summary>
        /// The escaped <c>name=value</c> pairs, in the order they were added.
        /// </summary>
        private readonly List<string> parameters = [];

        /// <summary>
        /// Adds a boolean flag, which is sent only when it is set: an unset flag is the server's default.
        /// </summary>
        /// <param name="name">The name of the parameter.</param>
        /// <param name="value">The value of the flag.</param>
        public void Add(string name, bool value)
        {
            if (value)
            {
                this.parameters.Add($"{Uri.EscapeDataString(name)}=true");
            }
        }

        /// <summary>
        /// Returns the query string.
        /// </summary>
        /// <returns>
        /// An empty string when no parameter was added; otherwise the pairs joined by <c>&amp;</c>, after a
        /// <c>?</c>.
        /// </returns>
        public override string ToString() => this.parameters.Count == 0 ? string.Empty : $"?{string.Join("&", this.parameters)}";
    }
}
