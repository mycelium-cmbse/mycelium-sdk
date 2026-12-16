// ------------------------------------------------------------------------------------------------
//  <copyright file="ProjectInvitationMessagePackFormatter.cs" company="Starion Group S.A.">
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
    /// <see cref="ProjectInvitation" /> DTO using MessagePack.
    /// </summary>
    [GeneratedCode("Mycelium.SDK", "latest")]
    public sealed partial class ProjectInvitationMessagePackFormatter : MessagePackFormatterBase
    {
        /// <summary>Writes one DTO at the current position using the SDK wire layout.</summary>
        /// <param name="writer">The caller-owned writer.</param>
        /// <param name="dto">The DTO to serialize.</param>
        /// <param name="options">MessagePack settings, with the SDK resolver used for the DTO.</param>
        /// <exception cref="ArgumentNullException">The DTO or options are null.</exception>
        /// <exception cref="ArgumentException">The options require whole-message processing.</exception>
        /// <exception cref="MessagePackSerializationException">The DTO contains an invalid value or exceeds the depth limit.</exception>
        public void Serialize(ref MessagePackWriter writer, ProjectInvitation dto, MessagePackSerializerOptions options)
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
        public ProjectInvitation Deserialize(ref MessagePackReader reader, MessagePackSerializerOptions options)
        {
            return DataFormatterResolver.ReadDto<ProjectInvitation>(ref reader, options);
        }
    }

    /// <summary>Implements the positional wire layout for ProjectInvitation.</summary>
    /// <typeparam name="TWriteBuffer">The MessagePack output buffer.</typeparam>
    /// <typeparam name="TReadBuffer">The MessagePack input buffer.</typeparam>
    [GeneratedCode("Mycelium.SDK", "latest")]
    internal sealed partial class ProjectInvitationMessagePackFormatter<TWriteBuffer, TReadBuffer> : MessagePackFormatterBase<TWriteBuffer, TReadBuffer>, IMessagePackFormatter<TWriteBuffer, TReadBuffer, ProjectInvitation>
    {
        /// <summary>The formatter for Guid values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, Guid> formatterForGuid;

        /// <summary>The formatter for InvitationStatus values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, InvitationStatus> formatterForInvitationStatus;

        /// <summary>The formatter for ProjectMemberRole values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, ProjectMemberRole> formatterForProjectMemberRole;

        /// <summary>Resolves the nested formatters once for this buffer pair.</summary>
        /// <param name="resolver">The resolver that owns this formatter.</param>
        public override void Initialize(MessagePackFormatterResolver resolver)
        {
            base.Initialize(resolver);
            this.formatterForGuid = resolver.GetFormatter<TWriteBuffer, TReadBuffer, Guid>();
            this.formatterForInvitationStatus = resolver.GetFormatter<TWriteBuffer, TReadBuffer, InvitationStatus>();
            this.formatterForProjectMemberRole = resolver.GetFormatter<TWriteBuffer, TReadBuffer, ProjectMemberRole>();
        }

        /// <summary>
        /// Serializes an exact <see cref="ProjectInvitation" /> DTO.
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
        public void Serialize(ref TWriteBuffer writer, ref SerializeState state, ProjectInvitation dto)
        {
            if (dto == null)
            {
                throw new ArgumentNullException(nameof(dto));
            }

            writer.WriteArrayHeader(13);

            WriteNested(ref writer, ref state, this.formatterForGuid, dto.Id);
            WriteNested(ref writer, ref state, this.formatterForGuid, dto.CreatedBy);
            this.WriteRoundTripDateTime(ref writer, ref state, dto.CreatedOn);
            this.WriteRoundTripDateTime(ref writer, ref state, dto.ExpiresOn);
            if (dto.Invitee.HasValue)
            {
                WriteNested(ref writer, ref state, this.formatterForGuid, dto.Invitee.Value);
            }
            else
            {
                writer.WriteNil();
            }
            WriteNested(ref writer, ref state, this.StringFormatter, dto.InviteeEmail);
            if (dto.Ownerships == null)
            {
                writer.WriteNil();
            }
            else
            {
                writer.WriteArrayHeader(dto.Ownerships.Count);

                for (var i = 0; i < dto.Ownerships.Count; i++)
                {
                    WriteNested(ref writer, ref state, this.formatterForGuid, dto.Ownerships[i]);
                }
            }
            WriteNested(ref writer, ref state, this.formatterForGuid, dto.OwningProject);
            if (dto.RespondedOn.HasValue)
            {
                this.WriteRoundTripDateTime(ref writer, ref state, dto.RespondedOn.Value);
            }
            else
            {
                writer.WriteNil();
            }
            WriteNested(ref writer, ref state, this.formatterForProjectMemberRole, dto.Role);
            WriteNested(ref writer, ref state, this.formatterForInvitationStatus, dto.Status);
            WriteNested(ref writer, ref state, this.formatterForGuid, dto.UpdatedBy);
            this.WriteRoundTripDateTime(ref writer, ref state, dto.UpdatedOn);
        }

        /// <summary>
        /// Deserializes an exact <see cref="ProjectInvitation" /> DTO.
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
        public void Deserialize(ref TReadBuffer reader, ref DeserializeState state, ref ProjectInvitation result)
        {
            if (reader.TryReadNil())
            {
                throw new MessagePackSerializationException("ProjectInvitation may not be nil.");
            }

            var fieldCount = reader.ReadArrayHeader(ref state);

            if (fieldCount != 13)
            {
                throw new MessagePackSerializationException($"ProjectInvitation contains {fieldCount} fields; exactly 13 fields are required.");
            }

            var dto = new ProjectInvitation();

            dto.Id = ReadNested(ref reader, ref state, this.formatterForGuid);
            dto.CreatedBy = ReadNested(ref reader, ref state, this.formatterForGuid);
            dto.CreatedOn = this.ReadRoundTripDateTime(ref reader, ref state, "CreatedOn");
            dto.ExpiresOn = this.ReadRoundTripDateTime(ref reader, ref state, "ExpiresOn");
            if (reader.TryReadNil())
            {
                dto.Invitee = null;
            }
            else
            {
                dto.Invitee = ReadNested(ref reader, ref state, this.formatterForGuid);
            }
            dto.InviteeEmail = ReadNested(ref reader, ref state, this.StringFormatter);
            if (reader.TryReadNil())
            {
                dto.Ownerships = null;
            }
            else
            {
                var messagePackOwnershipsCount = reader.ReadArrayHeader(ref state);
                dto.Ownerships.Clear();

                if (dto.Ownerships.Capacity < messagePackOwnershipsCount)
                {
                    dto.Ownerships.Capacity = messagePackOwnershipsCount;
                }

                for (var i = 0; i < messagePackOwnershipsCount; i++)
                {
                    dto.Ownerships.Add(ReadNested(ref reader, ref state, this.formatterForGuid));
                }
            }
            dto.OwningProject = ReadNested(ref reader, ref state, this.formatterForGuid);
            if (reader.TryReadNil())
            {
                dto.RespondedOn = null;
            }
            else
            {
                dto.RespondedOn = this.ReadRoundTripDateTime(ref reader, ref state, "RespondedOn");
            }
            dto.Role = ReadNested(ref reader, ref state, this.formatterForProjectMemberRole);
            dto.Status = ReadNested(ref reader, ref state, this.formatterForInvitationStatus);
            dto.UpdatedBy = ReadNested(ref reader, ref state, this.formatterForGuid);
            dto.UpdatedOn = this.ReadRoundTripDateTime(ref reader, ref state, "UpdatedOn");

            result = dto;
        }
    }
}

// ------------------------------------------------------------------------------------------------
// --------THIS IS AN AUTOMATICALLY GENERATED FILE. ANY MANUAL CHANGES WILL BE OVERWRITTEN!--------
// ------------------------------------------------------------------------------------------------
