// ------------------------------------------------------------------------------------------------
//  <copyright file="MessagePackFormatterBase.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.Serializer.MessagePack
{
    using System.Globalization;

    using global::MessagePack;

    using SerializerFoundation;

    /// <summary>Provides the string and timestamp operations for caller-owned MessagePack readers and writers.</summary>
    public abstract class MessagePackFormatterBase
    {
        /// <summary>Writes a required string.</summary>
        /// <param name="writer">The output writer.</param>
        /// <param name="value">The value to write.</param>
        /// <param name="valueDescription">The field name used in validation errors.</param>
        /// <exception cref="MessagePackSerializationException">The value is null.</exception>
        protected static void WriteRequiredString(ref MessagePackWriter writer, string value, string valueDescription)
        {
            writer.WriteString(RequireString(value, valueDescription));
        }

        /// <summary>Reads a required string.</summary>
        /// <param name="reader">The input reader.</param>
        /// <param name="valueDescription">The field name used in validation errors.</param>
        /// <returns>The decoded string.</returns>
        /// <exception cref="MessagePackSerializationException">The value is nil or not a string.</exception>
        protected static string ReadRequiredString(ref MessagePackReader reader, string valueDescription)
        {
            return RequireString(reader.ReadString(), valueDescription);
        }

        /// <summary>Writes an invariant round-trip timestamp.</summary>
        /// <param name="writer">The output writer.</param>
        /// <param name="value">The date and time to write.</param>
        protected static void WriteRoundTripDateTime(ref MessagePackWriter writer, DateTime value)
        {
            writer.WriteString(FormatTimestamp(value));
        }

        /// <summary>Reads an invariant round-trip timestamp.</summary>
        /// <param name="reader">The input reader.</param>
        /// <param name="valueDescription">The field name used in validation errors.</param>
        /// <returns>The decoded date and time.</returns>
        /// <exception cref="MessagePackSerializationException">The timestamp is nil or malformed.</exception>
        protected static DateTime ReadRoundTripDateTime(ref MessagePackReader reader, string valueDescription)
        {
            return ParseTimestamp(ReadRequiredString(ref reader, valueDescription), valueDescription);
        }

        /// <summary>Validates a required string in either buffer API.</summary>
        /// <param name="value">The string to validate.</param>
        /// <param name="description">The field name.</param>
        /// <returns>The non-null value.</returns>
        /// <exception cref="MessagePackSerializationException">The value is null.</exception>
        internal static string RequireString(string value, string description)
        {
            return value ?? throw new MessagePackSerializationException($"String value '{description}' may not be null.");
        }

        /// <summary>Formats the SDK timestamp representation.</summary>
        /// <param name="value">The date and time to encode.</param>
        /// <returns>The invariant round-trip representation.</returns>
        internal static string FormatTimestamp(DateTime value) => value.ToString("o", CultureInfo.InvariantCulture);

        /// <summary>Parses the SDK timestamp representation.</summary>
        /// <param name="value">The encoded timestamp.</param>
        /// <param name="valueDescription">The field name.</param>
        /// <returns>The decoded date and time.</returns>
        /// <exception cref="MessagePackSerializationException">The timestamp is malformed.</exception>
        internal static DateTime ParseTimestamp(string value, string valueDescription)
        {
            if (!DateTime.TryParseExact(value, "o", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var result))
            {
                throw new MessagePackSerializationException($"DateTime value '{valueDescription}' is not in the invariant round-trip format.");
            }

            return result;
        }
    }

    /// <summary>Provides the buffer operations used by native MessagePack 4 formatters.</summary>
    /// <typeparam name="TWriteBuffer">The MessagePack output buffer.</typeparam>
    /// <typeparam name="TReadBuffer">The MessagePack input buffer.</typeparam>
    internal abstract class MessagePackFormatterBase<TWriteBuffer, TReadBuffer> : MessagePackFormatterBase
#if NET9_0_OR_GREATER
        where TWriteBuffer : struct, IWriteBuffer, allows ref struct
        where TReadBuffer : struct, IReadBuffer, allows ref struct
#else
        where TWriteBuffer : struct, IWriteBuffer
        where TReadBuffer : struct, IReadBuffer
#endif
    {
        /// <summary>Gets the resolver's cached string formatter.</summary>
        protected IMessagePackFormatter<TWriteBuffer, TReadBuffer, string> StringFormatter { get; private set; }

        /// <summary>Resolves the string formatter shared by SDK wire representations.</summary>
        /// <param name="resolver">The resolver that owns this formatter.</param>
        public virtual void Initialize(MessagePackFormatterResolver resolver)
        {
            this.StringFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, string>();
        }

        /// <summary>Writes a nested value within the message depth budget.</summary>
        /// <typeparam name="T">The nested value type.</typeparam>
        /// <param name="writer">The output buffer.</param>
        /// <param name="state">The current message state.</param>
        /// <param name="formatter">The nested formatter.</param>
        /// <param name="value">The value to encode.</param>
        /// <exception cref="MessagePackSerializationException">The maximum depth is exceeded or the value is invalid.</exception>
        protected static void WriteNested<T>(ref TWriteBuffer writer, ref SerializeState state, IMessagePackFormatter<TWriteBuffer, TReadBuffer, T> formatter, T value)
        {
            state.Enter();

            try
            {
                formatter.Serialize(ref writer, ref state, value);
            }
            finally
            {
                state.Exit();
            }
        }

        /// <summary>Reads a nested value within the message depth budget.</summary>
        /// <typeparam name="T">The nested value type.</typeparam>
        /// <param name="reader">The input buffer.</param>
        /// <param name="state">The current message state.</param>
        /// <param name="formatter">The nested formatter.</param>
        /// <returns>The decoded value.</returns>
        /// <exception cref="MessagePackSerializationException">The maximum depth is exceeded or the encoded value is invalid.</exception>
        protected static T ReadNested<T>(ref TReadBuffer reader, ref DeserializeState state, IMessagePackFormatter<TWriteBuffer, TReadBuffer, T> formatter)
        {
            state.Enter();

            try
            {
                T value = default;
                formatter.Deserialize(ref reader, ref state, ref value);
                return value;
            }
            finally
            {
                state.Exit();
            }
        }

        /// <summary>
        /// Writes a required string value.
        /// </summary>
        /// <param name="writer">
        /// The MessagePack writer that receives the string.
        /// </param>
        /// <param name="state">The current message state.</param>
        /// <param name="value">
        /// The string to write.
        /// </param>
        /// <param name="valueDescription">
        /// The modeled value description used in validation messages.
        /// </param>
        /// <exception cref="MessagePackSerializationException">
        /// Thrown when <paramref name="value" /> is <see langword="null" />.
        /// </exception>
        protected void WriteRequiredString(ref TWriteBuffer writer, ref SerializeState state, string value, string valueDescription)
        {
            WriteNested(ref writer, ref state, this.StringFormatter, RequireString(value, valueDescription));
        }

        /// <summary>
        /// Reads a required string value.
        /// </summary>
        /// <param name="reader">
        /// The MessagePack reader from which the string is read.
        /// </param>
        /// <param name="state">The current message state.</param>
        /// <param name="valueDescription">
        /// The modeled value description used in validation messages.
        /// </param>
        /// <returns>
        /// The decoded non-null string.
        /// </returns>
        /// <exception cref="MessagePackSerializationException">
        /// Thrown when the value is <c>nil</c> or is not a MessagePack string.
        /// </exception>
        protected string ReadRequiredString(ref TReadBuffer reader, ref DeserializeState state, string valueDescription)
        {
            return RequireString(ReadNested(ref reader, ref state, this.StringFormatter), valueDescription);
        }

        /// <summary>
        /// Writes a date and time as an invariant round-trip MessagePack string.
        /// </summary>
        /// <param name="writer">
        /// The MessagePack writer that receives the date and time.
        /// </param>
        /// <param name="state">The current message state.</param>
        /// <param name="value">
        /// The date and time to write.
        /// </param>
        protected void WriteRoundTripDateTime(ref TWriteBuffer writer, ref SerializeState state, DateTime value)
        {
            WriteNested(ref writer, ref state, this.StringFormatter, FormatTimestamp(value));
        }

        /// <summary>
        /// Reads a date and time from an invariant round-trip MessagePack string.
        /// </summary>
        /// <param name="reader">
        /// The MessagePack reader from which the date and time is read.
        /// </param>
        /// <param name="state">The current message state.</param>
        /// <param name="valueDescription">
        /// The modeled value description used in validation messages.
        /// </param>
        /// <returns>
        /// The decoded date and time.
        /// </returns>
        /// <exception cref="MessagePackSerializationException">
        /// Thrown when the value is <c>nil</c>, is not a MessagePack string, or is not in the invariant round-trip format.
        /// </exception>
        protected DateTime ReadRoundTripDateTime(ref TReadBuffer reader, ref DeserializeState state, string valueDescription)
        {
            return ParseTimestamp(this.ReadRequiredString(ref reader, ref state, valueDescription), valueDescription);
        }
    }
}
