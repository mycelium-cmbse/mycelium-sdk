// ------------------------------------------------------------------------------------------------
//  <copyright file="GuidExtensions.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.Library
{
    using System;
    using System.Security.Cryptography;
    using System.Text;

    /// <summary>
    /// Extends <see cref="Guid"/> with name-based version 5 UUIDs, as RFC 4122 §4.3 defines them.
    /// </summary>
    public static class GuidExtensions
    {
        /// <summary>
        /// The RFC 4122 name space of URLs, <c>NameSpace_URL</c>.
        /// </summary>
        private static readonly Guid UrlNamespaceId = new("6ba7b811-9dad-11d1-80b4-00c04fd430c8");

        extension(Guid)
        {
            /// <summary>
            /// Gets the RFC 4122 name space of URLs, <c>NameSpace_URL</c>.
            /// </summary>
            public static Guid UrlNamespace
            {
                get { return UrlNamespaceId; }
            }
        }

        /// <param name="namespaceId">The UUID of the name space.</param>
        extension(Guid namespaceId)
        {
            /// <summary>
            /// Creates the version 5 UUID of a name within this name space.
            /// </summary>
            /// <param name="name">The name, hashed as its UTF-8 bytes.</param>
            /// <returns>The version 5 UUID of <paramref name="name"/> in this name space.</returns>
            /// <exception cref="ArgumentNullException">Thrown when <paramref name="name"/> is <see langword="null"/>.</exception>
            public Guid CreateNameBasedUuid(string name)
            {
                if (name == null)
                {
                    throw new ArgumentNullException(nameof(name));
                }

                var namespaceBytes = namespaceId.ToByteArray();
                SwapGuidByteOrder(namespaceBytes);

                byte[] input = [.. namespaceBytes, .. Encoding.UTF8.GetBytes(name)];
                byte[] hash;

                // RFC 4122 §4.3 mandates SHA-1 for version 5: the hash derives an identifier and protects nothing.
                using (var sha1 = SHA1.Create())
                {
                    hash = sha1.ComputeHash(input);
                }

                var uuidBytes = hash[..16];
                uuidBytes[6] = (byte)((uuidBytes[6] & 0x0F) | 0x50);
                uuidBytes[8] = (byte)((uuidBytes[8] & 0x3F) | 0x80);
                SwapGuidByteOrder(uuidBytes);

                return new Guid(uuidBytes);
            }
        }

        /// <summary>
        /// Converts the bytes of a UUID between the RFC 4122 network order and the little-endian layout of the first three fields of a <see cref="Guid"/>.
        /// </summary>
        /// <param name="bytes">The 16 bytes of the UUID, converted in place.</param>
        private static void SwapGuidByteOrder(byte[] bytes)
        {
            Array.Reverse(bytes, 0, 4);
            Array.Reverse(bytes, 4, 2);
            Array.Reverse(bytes, 6, 2);
        }
    }
}
