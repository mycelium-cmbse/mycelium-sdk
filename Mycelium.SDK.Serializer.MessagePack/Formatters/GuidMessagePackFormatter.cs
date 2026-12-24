// ------------------------------------------------------------------------------------------------
//  <copyright file="GuidMessagePackFormatter.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.Serializer.MessagePack
{
    using global::MessagePack;

    /// <summary>
    /// Encodes identifiers as binary values in the default .NET Guid byte layout.
    /// </summary>
    /// <typeparam name="TWriteBuffer">The output buffer.</typeparam>
    /// <typeparam name="TReadBuffer">The input buffer.</typeparam>
    internal sealed partial class GuidMessagePackFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, Guid>
    {
        /// <summary>Initializes the binary formatter, which has no nested values.</summary>
        /// <param name="resolver">The owning resolver.</param>
        public void Initialize(MessagePackFormatterResolver resolver)
        {
        }

        /// <summary>
        /// Writes an identifier as a 16-byte binary value in the default .NET Guid byte layout.
        /// </summary>
        /// <param name="buffer">
        /// The MessagePack writer that receives the encoded value.
        /// </param>
        /// <param name="value">
        /// The identifier to write.
        /// </param>
        /// <param name="state">The current message state.</param>
        /// <exception cref="MessagePackSerializationException">
        /// Thrown when the identifier cannot be written as a 16-byte binary value.
        /// </exception>
        public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, Guid value)
        {
            Span<byte> bytes = stackalloc byte[16];

            if (!value.TryWriteBytes(bytes))
            {
                throw new MessagePackSerializationException("The Guid could not be written as a 16-byte binary value.");
            }

            buffer.WriteBinary(bytes);
        }

        /// <summary>
        /// Reads an identifier from a 16-byte binary value in the default .NET Guid byte layout.
        /// </summary>
        /// <param name="buffer">
        /// The MessagePack reader from which the encoded value is read.
        /// </param>
        /// <param name="state">The current message state.</param>
        /// <param name="value">The decoded value.</param>
        /// <exception cref="MessagePackSerializationException">
        /// Thrown when the value is <c>nil</c>, is not binary, or does not contain exactly 16 bytes.
        /// </exception>
        public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref Guid value)
        {
            var length = buffer.ReadBinHeader();

            if (length != 16)
            {
                throw new MessagePackSerializationException($"Expected Guid as 16 bytes, but found {length} bytes.");
            }

            Span<byte> bytes = stackalloc byte[16];
            buffer.CopyTo(bytes);
            buffer.Advance(length);
            value = new Guid(bytes);
        }
    }
}
