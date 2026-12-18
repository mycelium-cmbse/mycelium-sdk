// ------------------------------------------------------------------------------------------------
//  <copyright file="OrganizationPolicyMessagePackFormatter.cs" company="Starion Group S.A.">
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
    /// <see cref="OrganizationPolicy" /> DTO using MessagePack.
    /// </summary>
    [GeneratedCode("Mycelium.SDK", "latest")]
    public sealed partial class OrganizationPolicyMessagePackFormatter : MessagePackFormatterBase
    {
        /// <summary>Writes one DTO at the current position using the SDK wire layout.</summary>
        /// <param name="writer">The caller-owned writer.</param>
        /// <param name="dto">The DTO to serialize.</param>
        /// <param name="options">MessagePack settings, with the SDK resolver used for the DTO.</param>
        /// <exception cref="ArgumentNullException">The DTO or options are null.</exception>
        /// <exception cref="ArgumentException">The options require whole-message processing.</exception>
        /// <exception cref="MessagePackSerializationException">The DTO contains an invalid value or exceeds the depth limit.</exception>
        public void Serialize(ref MessagePackWriter writer, OrganizationPolicy dto, MessagePackSerializerOptions options)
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
        public OrganizationPolicy Deserialize(ref MessagePackReader reader, MessagePackSerializerOptions options)
        {
            return DataFormatterResolver.ReadDto<OrganizationPolicy>(ref reader, options);
        }
    }

    /// <summary>Implements the positional wire layout for OrganizationPolicy.</summary>
    /// <typeparam name="TWriteBuffer">The MessagePack output buffer.</typeparam>
    /// <typeparam name="TReadBuffer">The MessagePack input buffer.</typeparam>
    [GeneratedCode("Mycelium.SDK", "latest")]
    internal sealed partial class OrganizationPolicyMessagePackFormatter<TWriteBuffer, TReadBuffer> : MessagePackFormatterBase<TWriteBuffer, TReadBuffer>, IMessagePackFormatter<TWriteBuffer, TReadBuffer, OrganizationPolicy>
    {
        /// <summary>The formatter for Guid values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, Guid> formatterForGuid;

        /// <summary>The formatter for ProjectLifecycleKind values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, ProjectLifecycleKind> formatterForProjectLifecycleKind;

        /// <summary>Resolves the nested formatters once for this buffer pair.</summary>
        /// <param name="resolver">The resolver that owns this formatter.</param>
        public override void Initialize(MessagePackFormatterResolver resolver)
        {
            base.Initialize(resolver);
            this.formatterForGuid = resolver.GetFormatter<TWriteBuffer, TReadBuffer, Guid>();
            this.formatterForProjectLifecycleKind = resolver.GetFormatter<TWriteBuffer, TReadBuffer, ProjectLifecycleKind>();
        }

        /// <summary>
        /// Serializes an exact <see cref="OrganizationPolicy" /> DTO.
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
        public void Serialize(ref TWriteBuffer writer, ref SerializeState state, OrganizationPolicy dto)
        {
            if (dto == null)
            {
                throw new ArgumentNullException(nameof(dto));
            }

            writer.WriteArrayHeader(9);

            WriteNested(ref writer, ref state, this.formatterForGuid, dto.Id);
            writer.WriteBoolean(dto.AllowProjectCreation);
            WriteNested(ref writer, ref state, this.formatterForGuid, dto.CreatedBy);
            this.WriteRoundTripDateTime(ref writer, ref state, dto.CreatedOn);
            WriteNested(ref writer, ref state, this.formatterForProjectLifecycleKind, dto.DefaultProjectLifecycleOnCreate);
            writer.WriteBoolean(dto.GrantReadOnlyViewForAudit);
            WriteNested(ref writer, ref state, this.formatterForGuid, dto.OwningOrganization);
            WriteNested(ref writer, ref state, this.formatterForGuid, dto.UpdatedBy);
            this.WriteRoundTripDateTime(ref writer, ref state, dto.UpdatedOn);
        }

        /// <summary>
        /// Deserializes an exact <see cref="OrganizationPolicy" /> DTO.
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
        public void Deserialize(ref TReadBuffer reader, ref DeserializeState state, ref OrganizationPolicy result)
        {
            if (reader.TryReadNil())
            {
                throw new MessagePackSerializationException("OrganizationPolicy may not be nil.");
            }

            var fieldCount = reader.ReadArrayHeader(ref state);

            if (fieldCount != 9)
            {
                throw new MessagePackSerializationException($"OrganizationPolicy contains {fieldCount} fields; exactly 9 fields are required.");
            }

            var dto = new OrganizationPolicy();

            dto.Id = ReadNested(ref reader, ref state, this.formatterForGuid);
            dto.AllowProjectCreation = reader.ReadBoolean();
            dto.CreatedBy = ReadNested(ref reader, ref state, this.formatterForGuid);
            dto.CreatedOn = this.ReadRoundTripDateTime(ref reader, ref state, "CreatedOn");
            dto.DefaultProjectLifecycleOnCreate = ReadNested(ref reader, ref state, this.formatterForProjectLifecycleKind);
            dto.GrantReadOnlyViewForAudit = reader.ReadBoolean();
            dto.OwningOrganization = ReadNested(ref reader, ref state, this.formatterForGuid);
            dto.UpdatedBy = ReadNested(ref reader, ref state, this.formatterForGuid);
            dto.UpdatedOn = this.ReadRoundTripDateTime(ref reader, ref state, "UpdatedOn");

            result = dto;
        }
    }
}

// ------------------------------------------------------------------------------------------------
// --------THIS IS AN AUTOMATICALLY GENERATED FILE. ANY MANUAL CHANGES WILL BE OVERWRITTEN!--------
// ------------------------------------------------------------------------------------------------
