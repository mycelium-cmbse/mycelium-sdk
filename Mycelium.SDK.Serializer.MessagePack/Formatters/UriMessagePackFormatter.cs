// ------------------------------------------------------------------------------------------------
//  <copyright file="UriMessagePackFormatter.cs" company="Starion Group S.A.">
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
    /// Encodes a non-null relative or absolute URI using its original string.
    /// </summary>
    /// <typeparam name="TWriteBuffer">The output buffer.</typeparam>
    /// <typeparam name="TReadBuffer">The input buffer.</typeparam>
    internal sealed partial class UriMessagePackFormatter<TWriteBuffer, TReadBuffer> : MessagePackFormatterBase<TWriteBuffer, TReadBuffer>, IMessagePackFormatter<TWriteBuffer, TReadBuffer, Uri>
    {
        /// <summary>
        /// Writes a non-null relative or absolute URI using its original string.
        /// </summary>
        /// <param name="buffer">
        /// The MessagePack writer that receives the encoded value.
        /// </param>
        /// <param name="value">
        /// The non-null URI to write.
        /// </param>
        /// <param name="state">The current message state.</param>
        /// <exception cref="MessagePackSerializationException">
        /// Thrown when <paramref name="value" /> is <see langword="null" />.
        /// </exception>
        public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, Uri value)
        {
            if (value == null)
            {
                throw new MessagePackSerializationException("URI value may not be null.");
            }

            WriteNested(ref buffer, ref state, this.StringFormatter, value.OriginalString);
        }

        /// <summary>
        /// Reads a non-null relative or absolute URI from its original string.
        /// </summary>
        /// <param name="buffer">
        /// The MessagePack reader from which the encoded value is read.
        /// </param>
        /// <param name="state">The current message state.</param>
        /// <param name="value">The decoded value.</param>
        /// <exception cref="MessagePackSerializationException">
        /// Thrown when the value is <c>nil</c>, is not a string, or is not a valid relative or absolute URI.
        /// </exception>
        public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref Uri value)
        {
            var text = this.ReadRequiredString(ref buffer, ref state, "URI");

            try
            {
                value = new Uri(text, UriKind.RelativeOrAbsolute);
            }
            catch (UriFormatException exception)
            {
                throw new MessagePackSerializationException("URI value is invalid.", exception);
            }
        }
    }
}
