// ------------------------------------------------------------------------------------------------
//  <copyright file="CommentMessagePackFormatter.cs" company="Starion Group S.A.">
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

    using Mycelium.SDK.DTO;
    using Mycelium.SDK.Serializer.MessagePack.Helpers;

    /// <summary>
    /// Serializes and deserializes an exact
    /// <see cref="Comment" /> DTO using MessagePack.
    /// </summary>
    [GeneratedCode("Mycelium.SDK", "latest")]
    public sealed partial class CommentMessagePackFormatter : MessagePackFormatterBase
    {
        /// <summary>Writes one DTO at the current position using the SDK wire layout.</summary>
        /// <param name="writer">The caller-owned writer.</param>
        /// <param name="dto">The DTO to serialize.</param>
        /// <param name="options">MessagePack settings, with the SDK resolver used for the DTO.</param>
        /// <exception cref="ArgumentNullException">The DTO or options are null.</exception>
        /// <exception cref="ArgumentException">The options require whole-message processing.</exception>
        /// <exception cref="MessagePackSerializationException">The DTO contains an invalid value or exceeds the depth limit.</exception>
        public void Serialize(ref MessagePackWriter writer, Comment dto, MessagePackSerializerOptions options)
        {
            DataFormatterResolver.WriteDto(ref writer, dto, options);
        }

        /// <summary>Reads one DTO at the current position, leaving subsequent values unread.</summary>
        /// <param name="reader">The caller-owned reader.</param>
        /// <param name="options">MessagePack settings, with the SDK resolver used for the DTO.</param>
        /// <returns>The decoded DTO.</returns>
        /// <exception cref="ArgumentNullException">The options are null.</exception>
        /// <exception cref="ArgumentException">The options require whole-message processing.</exception>
        /// <exception cref="MessagePackSerializationException">The encoded DTO is invalid or exceeds the depth limit.</exception>
        public Comment Deserialize(ref MessagePackReader reader, MessagePackSerializerOptions options)
        {
            return DataFormatterResolver.ReadDto<Comment>(ref reader, options);
        }
    }

    /// <summary>Implements the positional wire layout for Comment.</summary>
    /// <typeparam name="TWriteBuffer">The MessagePack output buffer.</typeparam>
    /// <typeparam name="TReadBuffer">The MessagePack input buffer.</typeparam>
    [GeneratedCode("Mycelium.SDK", "latest")]
    internal sealed partial class CommentMessagePackFormatter<TWriteBuffer, TReadBuffer> : MessagePackFormatterBase<TWriteBuffer, TReadBuffer>, IMessagePackFormatter<TWriteBuffer, TReadBuffer, Comment>
    {
        /// <summary>The formatter for CommentStatus values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, CommentStatus> formatterForCommentStatus;

        /// <summary>The formatter for Guid values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, Guid> formatterForGuid;

        /// <summary>Resolves the nested formatters once for this buffer pair.</summary>
        /// <param name="resolver">The resolver that owns this formatter.</param>
        public override void Initialize(MessagePackFormatterResolver resolver)
        {
            base.Initialize(resolver);
            this.formatterForCommentStatus = resolver.GetFormatter<TWriteBuffer, TReadBuffer, CommentStatus>();
            this.formatterForGuid = resolver.GetFormatter<TWriteBuffer, TReadBuffer, Guid>();
        }

        /// <summary>
        /// Serializes an exact <see cref="Comment" /> DTO.
        /// </summary>
        /// <param name="writer">
        /// The MessagePack writer that receives the serialized DTO.
        /// </param>
        /// <param name="dto">
        /// The DTO to serialize.
        /// </param>
        /// <param name="state">The state of the current message.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="dto" /> is <see langword="null" />.
        /// </exception>
        /// <exception cref="MessagePackSerializationException">
        /// Thrown when a DTO property contains a value that is invalid for its approved
        /// MessagePack representation.
        /// </exception>
        public void Serialize(ref TWriteBuffer writer, ref SerializeState state, Comment dto)
        {
            if (dto == null)
            {
                throw new ArgumentNullException(nameof(dto));
            }

            writer.WriteArrayHeader(11);

            WriteNested(ref writer, ref state, this.formatterForGuid, dto.Id);
            this.WriteRequiredString(ref writer, ref state, dto.Content, "Content");
            WriteNested(ref writer, ref state, this.formatterForGuid, dto.CreatedBy);
            this.WriteRoundTripDateTime(ref writer, ref state, dto.CreatedOn);
            WriteNested(ref writer, ref state, this.formatterForGuid, dto.OwningReview);
            if (dto.Quotes.HasValue)
            {
                WriteNested(ref writer, ref state, this.formatterForGuid, dto.Quotes.Value);
            }
            else
            {
                writer.WriteNil();
            }
            if (dto.Replies == null)
            {
                writer.WriteNil();
            }
            else
            {
                writer.WriteArrayHeader(dto.Replies.Count);

                for (var i = 0; i < dto.Replies.Count; i++)
                {
                    WriteNested(ref writer, ref state, this.formatterForGuid, dto.Replies[i]);
                }
            }
            WriteNested(ref writer, ref state, this.formatterForCommentStatus, dto.Status);
            WriteNested(ref writer, ref state, this.formatterForGuid, dto.TargetElementId);
            WriteNested(ref writer, ref state, this.formatterForGuid, dto.UpdatedBy);
            this.WriteRoundTripDateTime(ref writer, ref state, dto.UpdatedOn);
        }

        /// <summary>
        /// Deserializes an exact <see cref="Comment" /> DTO.
        /// </summary>
        /// <param name="reader">
        /// The MessagePack reader from which the DTO is deserialized.
        /// </param>
        /// <param name="state">The state of the current message.</param>
        /// <param name="result">The decoded value.</param>
        /// <exception cref="MessagePackSerializationException">
        /// Thrown when the encoded DTO is <c>nil</c>, has an incorrect field count or contains
        /// a value that is invalid for its approved MessagePack representation.
        /// </exception>
        public void Deserialize(ref TReadBuffer reader, ref DeserializeState state, ref Comment result)
        {
            if (reader.TryReadNil())
            {
                throw new MessagePackSerializationException("Comment may not be nil.");
            }

            var fieldCount = reader.ReadArrayHeader(ref state);

            if (fieldCount != 11)
            {
                throw new MessagePackSerializationException($"Comment contains {fieldCount} fields; exactly 11 fields are required.");
            }

            var dto = new Comment();

            dto.Id = ReadNested(ref reader, ref state, this.formatterForGuid);
            dto.Content = this.ReadRequiredString(ref reader, ref state, "Content");
            dto.CreatedBy = ReadNested(ref reader, ref state, this.formatterForGuid);
            dto.CreatedOn = this.ReadRoundTripDateTime(ref reader, ref state, "CreatedOn");
            dto.OwningReview = ReadNested(ref reader, ref state, this.formatterForGuid);
            if (reader.TryReadNil())
            {
                dto.Quotes = null;
            }
            else
            {
                dto.Quotes = ReadNested(ref reader, ref state, this.formatterForGuid);
            }
            if (reader.TryReadNil())
            {
                dto.Replies = null;
            }
            else
            {
                var messagePackRepliesCount = reader.ReadArrayHeader(ref state);
                dto.Replies.Clear();

                if (dto.Replies.Capacity < messagePackRepliesCount)
                {
                    dto.Replies.Capacity = messagePackRepliesCount;
                }

                for (var i = 0; i < messagePackRepliesCount; i++)
                {
                    dto.Replies.Add(ReadNested(ref reader, ref state, this.formatterForGuid));
                }
            }
            dto.Status = ReadNested(ref reader, ref state, this.formatterForCommentStatus);
            dto.TargetElementId = ReadNested(ref reader, ref state, this.formatterForGuid);
            dto.UpdatedBy = ReadNested(ref reader, ref state, this.formatterForGuid);
            dto.UpdatedOn = this.ReadRoundTripDateTime(ref reader, ref state, "UpdatedOn");

            result = dto;
        }
    }
}

// ------------------------------------------------------------------------------------------------
// --------THIS IS AN AUTOMATICALLY GENERATED FILE. ANY MANUAL CHANGES WILL BE OVERWRITTEN!--------
// ------------------------------------------------------------------------------------------------
