// ------------------------------------------------------------------------------------------------
//  <copyright file="ProjectLifecycleKindMessagePackFormatter.cs" company="Starion Group S.A.">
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
    /// <see cref="ProjectLifecycleKind" />.
    /// </summary>
    /// <typeparam name="TWriteBuffer">The MessagePack output buffer.</typeparam>
    /// <typeparam name="TReadBuffer">The MessagePack input buffer.</typeparam>
    [GeneratedCode("Mycelium.SDK", "latest")]
    internal sealed partial class ProjectLifecycleKindMessagePackFormatter<TWriteBuffer, TReadBuffer> : MessagePackFormatterBase<TWriteBuffer, TReadBuffer>, IMessagePackFormatter<TWriteBuffer, TReadBuffer, ProjectLifecycleKind>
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
        public void Serialize(ref TWriteBuffer writer, ref SerializeState state, ProjectLifecycleKind value)
        {
            WriteNested(ref writer, ref state, this.StringFormatter, value switch
            {
                ProjectLifecycleKind.Preparation => "preparation",
                ProjectLifecycleKind.Open => "open",
                ProjectLifecycleKind.Review => "review",
                ProjectLifecycleKind.Archived => "archived",
                _ => throw new MessagePackSerializationException($"Value '{value}' is not valid for ProjectLifecycleKind."),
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
        public void Deserialize(ref TReadBuffer reader, ref DeserializeState state, ref ProjectLifecycleKind result)
        {
            var value = this.ReadRequiredString(ref reader, ref state, "ProjectLifecycleKind");

            result = value switch
            {
                "preparation" => ProjectLifecycleKind.Preparation,
                "open" => ProjectLifecycleKind.Open,
                "review" => ProjectLifecycleKind.Review,
                "archived" => ProjectLifecycleKind.Archived,
                _ => throw new MessagePackSerializationException($"Value '{value}' is not valid for ProjectLifecycleKind."),
            };
        }
    }
}

// ------------------------------------------------------------------------------------------------
// --------THIS IS AN AUTOMATICALLY GENERATED FILE. ANY MANUAL CHANGES WILL BE OVERWRITTEN!--------
// ------------------------------------------------------------------------------------------------
