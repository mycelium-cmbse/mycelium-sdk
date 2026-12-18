// ------------------------------------------------------------------------------------------------
//  <copyright file="UserMessagePackFormatter.cs" company="Starion Group S.A.">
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
    /// <see cref="User" /> DTO using MessagePack.
    /// </summary>
    [GeneratedCode("Mycelium.SDK", "latest")]
    public sealed partial class UserMessagePackFormatter : MessagePackFormatterBase
    {
        /// <summary>Writes one DTO at the current position using the SDK wire layout.</summary>
        /// <param name="writer">The caller-owned writer.</param>
        /// <param name="dto">The DTO to serialize.</param>
        /// <param name="options">MessagePack settings, with the SDK resolver used for the DTO.</param>
        /// <exception cref="ArgumentNullException">The DTO or options are null.</exception>
        /// <exception cref="ArgumentException">The options require whole-message processing.</exception>
        /// <exception cref="MessagePackSerializationException">The DTO contains an invalid value or exceeds the depth limit.</exception>
        public void Serialize(ref MessagePackWriter writer, User dto, MessagePackSerializerOptions options)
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
        public User Deserialize(ref MessagePackReader reader, MessagePackSerializerOptions options)
        {
            return DataFormatterResolver.ReadDto<User>(ref reader, options);
        }
    }

    /// <summary>Implements the positional wire layout for User.</summary>
    /// <typeparam name="TWriteBuffer">The MessagePack output buffer.</typeparam>
    /// <typeparam name="TReadBuffer">The MessagePack input buffer.</typeparam>
    [GeneratedCode("Mycelium.SDK", "latest")]
    internal sealed partial class UserMessagePackFormatter<TWriteBuffer, TReadBuffer> : MessagePackFormatterBase<TWriteBuffer, TReadBuffer>, IMessagePackFormatter<TWriteBuffer, TReadBuffer, User>
    {
        /// <summary>The formatter for ActivationStatus values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, ActivationStatus> formatterForActivationStatus;

        /// <summary>The formatter for StringDictionary values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, Dictionary<string, string>> formatterForStringDictionary;

        /// <summary>The formatter for Guid values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, Guid> formatterForGuid;

        /// <summary>Resolves the nested formatters once for this buffer pair.</summary>
        /// <param name="resolver">The resolver that owns this formatter.</param>
        public override void Initialize(MessagePackFormatterResolver resolver)
        {
            base.Initialize(resolver);
            this.formatterForActivationStatus = resolver.GetFormatter<TWriteBuffer, TReadBuffer, ActivationStatus>();
            this.formatterForStringDictionary = resolver.GetFormatter<TWriteBuffer, TReadBuffer, Dictionary<string, string>>();
            this.formatterForGuid = resolver.GetFormatter<TWriteBuffer, TReadBuffer, Guid>();
        }

        /// <summary>
        /// Serializes an exact <see cref="User" /> DTO.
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
        public void Serialize(ref TWriteBuffer writer, ref SerializeState state, User dto)
        {
            if (dto == null)
            {
                throw new ArgumentNullException(nameof(dto));
            }

            writer.WriteArrayHeader(12);

            WriteNested(ref writer, ref state, this.formatterForGuid, dto.Id);
            WriteNested(ref writer, ref state, this.formatterForGuid, dto.CreatedBy);
            this.WriteRoundTripDateTime(ref writer, ref state, dto.CreatedOn);
            this.WriteRequiredString(ref writer, ref state, dto.Email, "Email");
            this.WriteRequiredString(ref writer, ref state, dto.ExternalIdentifier, "ExternalIdentifier");
            if (dto.IsPartOfOrganizations == null)
            {
                writer.WriteNil();
            }
            else
            {
                writer.WriteArrayHeader(dto.IsPartOfOrganizations.Count);

                for (var i = 0; i < dto.IsPartOfOrganizations.Count; i++)
                {
                    WriteNested(ref writer, ref state, this.formatterForGuid, dto.IsPartOfOrganizations[i]);
                }
            }
            if (dto.IsPartOfProjects == null)
            {
                writer.WriteNil();
            }
            else
            {
                writer.WriteArrayHeader(dto.IsPartOfProjects.Count);

                for (var i = 0; i < dto.IsPartOfProjects.Count; i++)
                {
                    WriteNested(ref writer, ref state, this.formatterForGuid, dto.IsPartOfProjects[i]);
                }
            }
            WriteNested(ref writer, ref state, this.formatterForActivationStatus, dto.Status);
            WriteNested(ref writer, ref state, this.formatterForGuid, dto.UpdatedBy);
            this.WriteRoundTripDateTime(ref writer, ref state, dto.UpdatedOn);
            this.WriteRequiredString(ref writer, ref state, dto.UserName, "UserName");
            if (dto.UserPreferences == null)
            {
                writer.WriteNil();
            }
            else
            {
                WriteNested(ref writer, ref state, this.formatterForStringDictionary, dto.UserPreferences);
            }
        }

        /// <summary>
        /// Deserializes an exact <see cref="User" /> DTO.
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
        public void Deserialize(ref TReadBuffer reader, ref DeserializeState state, ref User result)
        {
            if (reader.TryReadNil())
            {
                throw new MessagePackSerializationException("User may not be nil.");
            }

            var fieldCount = reader.ReadArrayHeader(ref state);

            if (fieldCount != 12)
            {
                throw new MessagePackSerializationException($"User contains {fieldCount} fields; exactly 12 fields are required.");
            }

            var dto = new User();

            dto.Id = ReadNested(ref reader, ref state, this.formatterForGuid);
            dto.CreatedBy = ReadNested(ref reader, ref state, this.formatterForGuid);
            dto.CreatedOn = this.ReadRoundTripDateTime(ref reader, ref state, "CreatedOn");
            dto.Email = this.ReadRequiredString(ref reader, ref state, "Email");
            dto.ExternalIdentifier = this.ReadRequiredString(ref reader, ref state, "ExternalIdentifier");
            if (reader.TryReadNil())
            {
                dto.IsPartOfOrganizations = null;
            }
            else
            {
                var messagePackIsPartOfOrganizationsCount = reader.ReadArrayHeader(ref state);
                dto.IsPartOfOrganizations.Clear();

                if (dto.IsPartOfOrganizations.Capacity < messagePackIsPartOfOrganizationsCount)
                {
                    dto.IsPartOfOrganizations.Capacity = messagePackIsPartOfOrganizationsCount;
                }

                for (var i = 0; i < messagePackIsPartOfOrganizationsCount; i++)
                {
                    dto.IsPartOfOrganizations.Add(ReadNested(ref reader, ref state, this.formatterForGuid));
                }
            }
            if (reader.TryReadNil())
            {
                dto.IsPartOfProjects = null;
            }
            else
            {
                var messagePackIsPartOfProjectsCount = reader.ReadArrayHeader(ref state);
                dto.IsPartOfProjects.Clear();

                if (dto.IsPartOfProjects.Capacity < messagePackIsPartOfProjectsCount)
                {
                    dto.IsPartOfProjects.Capacity = messagePackIsPartOfProjectsCount;
                }

                for (var i = 0; i < messagePackIsPartOfProjectsCount; i++)
                {
                    dto.IsPartOfProjects.Add(ReadNested(ref reader, ref state, this.formatterForGuid));
                }
            }
            dto.Status = ReadNested(ref reader, ref state, this.formatterForActivationStatus);
            dto.UpdatedBy = ReadNested(ref reader, ref state, this.formatterForGuid);
            dto.UpdatedOn = this.ReadRoundTripDateTime(ref reader, ref state, "UpdatedOn");
            dto.UserName = this.ReadRequiredString(ref reader, ref state, "UserName");
            if (reader.TryReadNil())
            {
                dto.UserPreferences = null;
            }
            else
            {
                dto.UserPreferences = ReadNested(ref reader, ref state, this.formatterForStringDictionary);
            }

            result = dto;
        }
    }
}

// ------------------------------------------------------------------------------------------------
// --------THIS IS AN AUTOMATICALLY GENERATED FILE. ANY MANUAL CHANGES WILL BE OVERWRITTEN!--------
// ------------------------------------------------------------------------------------------------
