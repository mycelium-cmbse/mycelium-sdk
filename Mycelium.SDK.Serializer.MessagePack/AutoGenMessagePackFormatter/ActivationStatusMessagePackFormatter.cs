// ------------------------------------------------------------------------------------------------
//  <copyright file="ActivationStatusMessagePackFormatter.cs" company="Starion Group S.A.">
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
    /// <see cref="ActivationStatus" />.
    /// </summary>
    /// <typeparam name="TWriteBuffer">The MessagePack output buffer.</typeparam>
    /// <typeparam name="TReadBuffer">The MessagePack input buffer.</typeparam>
    [GeneratedCode("Mycelium.SDK", "latest")]
    internal sealed partial class ActivationStatusMessagePackFormatter<TWriteBuffer, TReadBuffer> : MessagePackFormatterBase<TWriteBuffer, TReadBuffer>, IMessagePackFormatter<TWriteBuffer, TReadBuffer, ActivationStatus>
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
        public void Serialize(ref TWriteBuffer writer, ref SerializeState state, ActivationStatus value)
        {
            WriteNested(ref writer, ref state, this.StringFormatter, value switch
            {
                ActivationStatus.Active => "active",
                ActivationStatus.Pending => "pending",
                ActivationStatus.Suspended => "suspended",
                ActivationStatus.Archived => "archived",
                ActivationStatus.Deleted => "deleted",
                _ => throw new MessagePackSerializationException($"Value '{value}' is not valid for ActivationStatus."),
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
        public void Deserialize(ref TReadBuffer reader, ref DeserializeState state, ref ActivationStatus result)
        {
            var value = this.ReadRequiredString(ref reader, ref state, "ActivationStatus");

            result = value switch
            {
                "active" => ActivationStatus.Active,
                "pending" => ActivationStatus.Pending,
                "suspended" => ActivationStatus.Suspended,
                "archived" => ActivationStatus.Archived,
                "deleted" => ActivationStatus.Deleted,
                _ => throw new MessagePackSerializationException($"Value '{value}' is not valid for ActivationStatus."),
            };
        }
    }
}

// ------------------------------------------------------------------------------------------------
// --------THIS IS AN AUTOMATICALLY GENERATED FILE. ANY MANUAL CHANGES WILL BE OVERWRITTEN!--------
// ------------------------------------------------------------------------------------------------
