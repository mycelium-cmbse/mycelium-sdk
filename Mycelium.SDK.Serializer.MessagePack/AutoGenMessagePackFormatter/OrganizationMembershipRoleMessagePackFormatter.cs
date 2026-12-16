// ------------------------------------------------------------------------------------------------
//  <copyright file="OrganizationMembershipRoleMessagePackFormatter.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

// ------------------------------------------------------------------------------------------------
// --------THIS IS AN AUTOMATICALLY GENERATED FILE. ANY MANUAL CHANGES WILL BE OVERWRITTEN!--------
// ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.Serializer.MessagePack
{
    using System;
    using System.CodeDom.Compiler;

    using global::MessagePack;

    using Mycelium.SDK;

    /// <summary>
    /// Serializes and deserializes exact lowercase MessagePack values of
    /// <see cref="OrganizationMembershipRole" />.
    /// </summary>
    /// <typeparam name="TWriteBuffer">The MessagePack output buffer.</typeparam>
    /// <typeparam name="TReadBuffer">The MessagePack input buffer.</typeparam>
    [GeneratedCode("Mycelium.SDK", "latest")]
    internal sealed partial class OrganizationMembershipRoleMessagePackFormatter<TWriteBuffer, TReadBuffer> : MessagePackFormatterBase<TWriteBuffer, TReadBuffer>, IMessagePackFormatter<TWriteBuffer, TReadBuffer, OrganizationMembershipRole>
    {
        /// <summary>
        /// Writes the invariant-lowercase XMI literal of an enumeration value.
        /// </summary>
        /// <param name="writer">
        /// The MessagePack writer that receives the value.
        /// </param>
        /// <param name="value">
        /// The enumeration value to write.
        /// </param>
        /// <param name="state">The state of the current message.</param>
        /// <exception cref="MessagePackSerializationException">
        /// Thrown when <paramref name="value" /> is not a defined enumeration value.
        /// </exception>
        public void Serialize(ref TWriteBuffer writer, ref SerializeState state, OrganizationMembershipRole value)
        {
            WriteNested(ref writer, ref state, this.StringFormatter, value switch
            {
                OrganizationMembershipRole.Administrator => "administrator",
                OrganizationMembershipRole.Member => "member",
                OrganizationMembershipRole.Owner => "owner",
                _ => throw new MessagePackSerializationException($"Value '{value}' is not valid for OrganizationMembershipRole."),
            });
        }

        /// <summary>
        /// Reads an exact invariant-lowercase XMI literal as an enumeration value.
        /// </summary>
        /// <param name="reader">
        /// The MessagePack reader positioned on the value.
        /// </param>
        /// <param name="state">The state of the current message.</param>
        /// <param name="result">The decoded value.</param>
        /// <exception cref="MessagePackSerializationException">
        /// Thrown when the encoded value is not an exact lowercase string of a defined literal.
        /// </exception>
        public void Deserialize(ref TReadBuffer reader, ref DeserializeState state, ref OrganizationMembershipRole result)
        {
            var value = this.ReadRequiredString(ref reader, ref state, "OrganizationMembershipRole");

            result = value switch
            {
                "administrator" => OrganizationMembershipRole.Administrator,
                "member" => OrganizationMembershipRole.Member,
                "owner" => OrganizationMembershipRole.Owner,
                _ => throw new MessagePackSerializationException($"Value '{value}' is not valid for OrganizationMembershipRole."),
            };
        }
    }
}

// ------------------------------------------------------------------------------------------------
// --------THIS IS AN AUTOMATICALLY GENERATED FILE. ANY MANUAL CHANGES WILL BE OVERWRITTEN!--------
// ------------------------------------------------------------------------------------------------
