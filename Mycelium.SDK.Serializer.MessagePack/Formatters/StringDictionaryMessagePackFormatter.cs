// ------------------------------------------------------------------------------------------------
//  <copyright file="StringDictionaryMessagePackFormatter.cs" company="Starion Group S.A.">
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
    /// Encodes non-null string dictionaries as maps and reads keys using ordinal comparison.
    /// </summary>
    /// <typeparam name="TWriteBuffer">The output buffer.</typeparam>
    /// <typeparam name="TReadBuffer">The input buffer.</typeparam>
    internal sealed partial class StringDictionaryMessagePackFormatter<TWriteBuffer, TReadBuffer> : MessagePackFormatterBase<TWriteBuffer, TReadBuffer>, IMessagePackFormatter<TWriteBuffer, TReadBuffer, Dictionary<string, string>>
    {
        /// <summary>
        /// Writes a non-null string dictionary as a map in its existing enumeration order.
        /// </summary>
        /// <param name="buffer">
        /// The MessagePack writer that receives the encoded value.
        /// </param>
        /// <param name="value">
        /// The non-null dictionary whose keys and values are written.
        /// </param>
        /// <param name="state">The current message state.</param>
        /// <exception cref="MessagePackSerializationException">
        /// Thrown when <paramref name="value" /> or an entry's key or value is <see langword="null" />.
        /// </exception>
        public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, Dictionary<string, string> value)
        {
            if (value == null)
            {
                throw new MessagePackSerializationException("Dictionary value may not be null.");
            }

            buffer.WriteMapHeader(value.Count);

            foreach (var entry in value)
            {
                this.WriteRequiredString(ref buffer, ref state, entry.Key, "Dictionary key");
                this.WriteRequiredString(ref buffer, ref state, entry.Value, "Dictionary value");
            }
        }

        /// <summary>
        /// Reads a non-null string dictionary from a map with unique, non-null string keys and values.
        /// </summary>
        /// <param name="buffer">
        /// The MessagePack reader from which the encoded value is read.
        /// </param>
        /// <param name="state">The current message state.</param>
        /// <param name="value">The decoded value.</param>
        /// <exception cref="MessagePackSerializationException">
        /// Thrown when the value is <c>nil</c>, is not a map, contains non-string or <c>nil</c> entries, or contains duplicate keys.
        /// </exception>
        public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref Dictionary<string, string> value)
        {
            if (buffer.TryReadNil())
            {
                throw new MessagePackSerializationException("Dictionary value may not be nil.");
            }

            var count = buffer.ReadMapHeader(ref state);
            var result = new Dictionary<string, string>(count, StringComparer.Ordinal);

            for (var i = 0; i < count; i++)
            {
                var key = this.ReadRequiredString(ref buffer, ref state, "Dictionary key");
                var entryValue = this.ReadRequiredString(ref buffer, ref state, "Dictionary value");

                if (!result.TryAdd(key, entryValue))
                {
                    throw new MessagePackSerializationException($"Dictionary value contains duplicate key '{key}'.");
                }
            }

            value = result;
        }
    }
}
