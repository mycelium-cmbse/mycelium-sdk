// ------------------------------------------------------------------------------------------------
//  <copyright file="ReviewMessagePackFormatter.cs" company="Starion Group S.A.">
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
    /// <see cref="Review" /> DTO using MessagePack.
    /// </summary>
    [GeneratedCode("Mycelium.SDK", "latest")]
    public sealed partial class ReviewMessagePackFormatter : MessagePackFormatterBase
    {
        /// <summary>Writes one DTO at the current position using the SDK wire layout.</summary>
        /// <param name="writer">The caller-owned writer.</param>
        /// <param name="dto">The DTO to serialize.</param>
        /// <param name="options">MessagePack settings, with the SDK resolver used for the DTO.</param>
        /// <exception cref="ArgumentNullException">The DTO or options are null.</exception>
        /// <exception cref="ArgumentException">The options require whole-message processing.</exception>
        /// <exception cref="MessagePackSerializationException">The DTO contains an invalid value or exceeds the depth limit.</exception>
        public void Serialize(ref MessagePackWriter writer, Review dto, MessagePackSerializerOptions options)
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
        public Review Deserialize(ref MessagePackReader reader, MessagePackSerializerOptions options)
        {
            return DataFormatterResolver.ReadDto<Review>(ref reader, options);
        }
    }

    /// <summary>Implements the positional wire layout for Review.</summary>
    /// <typeparam name="TWriteBuffer">The MessagePack output buffer.</typeparam>
    /// <typeparam name="TReadBuffer">The MessagePack input buffer.</typeparam>
    [GeneratedCode("Mycelium.SDK", "latest")]
    internal sealed partial class ReviewMessagePackFormatter<TWriteBuffer, TReadBuffer> : MessagePackFormatterBase<TWriteBuffer, TReadBuffer>, IMessagePackFormatter<TWriteBuffer, TReadBuffer, Review>
    {
        /// <summary>The formatter for Guid values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, Guid> formatterForGuid;

        /// <summary>The formatter for ReviewStatus values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, ReviewStatus> formatterForReviewStatus;

        /// <summary>Resolves the nested formatters once for this buffer pair.</summary>
        /// <param name="resolver">The resolver that owns this formatter.</param>
        public override void Initialize(MessagePackFormatterResolver resolver)
        {
            base.Initialize(resolver);
            this.formatterForGuid = resolver.GetFormatter<TWriteBuffer, TReadBuffer, Guid>();
            this.formatterForReviewStatus = resolver.GetFormatter<TWriteBuffer, TReadBuffer, ReviewStatus>();
        }

        /// <summary>
        /// Serializes an exact <see cref="Review" /> DTO.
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
        public void Serialize(ref TWriteBuffer writer, ref SerializeState state, Review dto)
        {
            if (dto == null)
            {
                throw new ArgumentNullException(nameof(dto));
            }

            writer.WriteArrayHeader(13);

            WriteNested(ref writer, ref state, this.formatterForGuid, dto.Id);
            if (dto.Comments == null)
            {
                writer.WriteNil();
            }
            else
            {
                writer.WriteArrayHeader(dto.Comments.Count);

                for (var i = 0; i < dto.Comments.Count; i++)
                {
                    WriteNested(ref writer, ref state, this.formatterForGuid, dto.Comments[i]);
                }
            }
            WriteNested(ref writer, ref state, this.formatterForGuid, dto.CreatedBy);
            this.WriteRoundTripDateTime(ref writer, ref state, dto.CreatedOn);
            this.WriteRequiredString(ref writer, ref state, dto.Description, "Description");
            WriteNested(ref writer, ref state, this.formatterForGuid, dto.OwningProject);
            if (dto.Reviewers == null)
            {
                writer.WriteNil();
            }
            else
            {
                writer.WriteArrayHeader(dto.Reviewers.Count);

                for (var i = 0; i < dto.Reviewers.Count; i++)
                {
                    WriteNested(ref writer, ref state, this.formatterForGuid, dto.Reviewers[i]);
                }
            }
            WriteNested(ref writer, ref state, this.formatterForGuid, dto.SourceBranchId);
            WriteNested(ref writer, ref state, this.formatterForReviewStatus, dto.Status);
            WriteNested(ref writer, ref state, this.formatterForGuid, dto.TargetBranchId);
            this.WriteRequiredString(ref writer, ref state, dto.Title, "Title");
            WriteNested(ref writer, ref state, this.formatterForGuid, dto.UpdatedBy);
            this.WriteRoundTripDateTime(ref writer, ref state, dto.UpdatedOn);
        }

        /// <summary>
        /// Deserializes an exact <see cref="Review" /> DTO.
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
        public void Deserialize(ref TReadBuffer reader, ref DeserializeState state, ref Review result)
        {
            if (reader.TryReadNil())
            {
                throw new MessagePackSerializationException("Review may not be nil.");
            }

            var fieldCount = reader.ReadArrayHeader(ref state);

            if (fieldCount != 13)
            {
                throw new MessagePackSerializationException($"Review contains {fieldCount} fields; exactly 13 fields are required.");
            }

            var dto = new Review();

            dto.Id = ReadNested(ref reader, ref state, this.formatterForGuid);
            if (reader.TryReadNil())
            {
                dto.Comments = null;
            }
            else
            {
                var messagePackCommentsCount = reader.ReadArrayHeader(ref state);
                dto.Comments.Clear();

                if (dto.Comments.Capacity < messagePackCommentsCount)
                {
                    dto.Comments.Capacity = messagePackCommentsCount;
                }

                for (var i = 0; i < messagePackCommentsCount; i++)
                {
                    dto.Comments.Add(ReadNested(ref reader, ref state, this.formatterForGuid));
                }
            }
            dto.CreatedBy = ReadNested(ref reader, ref state, this.formatterForGuid);
            dto.CreatedOn = this.ReadRoundTripDateTime(ref reader, ref state, "CreatedOn");
            dto.Description = this.ReadRequiredString(ref reader, ref state, "Description");
            dto.OwningProject = ReadNested(ref reader, ref state, this.formatterForGuid);
            if (reader.TryReadNil())
            {
                dto.Reviewers = null;
            }
            else
            {
                var messagePackReviewersCount = reader.ReadArrayHeader(ref state);
                dto.Reviewers.Clear();

                if (dto.Reviewers.Capacity < messagePackReviewersCount)
                {
                    dto.Reviewers.Capacity = messagePackReviewersCount;
                }

                for (var i = 0; i < messagePackReviewersCount; i++)
                {
                    dto.Reviewers.Add(ReadNested(ref reader, ref state, this.formatterForGuid));
                }
            }
            dto.SourceBranchId = ReadNested(ref reader, ref state, this.formatterForGuid);
            dto.Status = ReadNested(ref reader, ref state, this.formatterForReviewStatus);
            dto.TargetBranchId = ReadNested(ref reader, ref state, this.formatterForGuid);
            dto.Title = this.ReadRequiredString(ref reader, ref state, "Title");
            dto.UpdatedBy = ReadNested(ref reader, ref state, this.formatterForGuid);
            dto.UpdatedOn = this.ReadRoundTripDateTime(ref reader, ref state, "UpdatedOn");

            result = dto;
        }
    }
}

// ------------------------------------------------------------------------------------------------
// --------THIS IS AN AUTOMATICALLY GENERATED FILE. ANY MANUAL CHANGES WILL BE OVERWRITTEN!--------
// ------------------------------------------------------------------------------------------------
