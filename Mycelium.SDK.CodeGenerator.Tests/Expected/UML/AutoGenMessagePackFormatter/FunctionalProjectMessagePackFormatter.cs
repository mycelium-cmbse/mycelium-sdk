// ------------------------------------------------------------------------------------------------
//  <copyright file="FunctionalProjectMessagePackFormatter.cs" company="Starion Group S.A.">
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
    /// <see cref="FunctionalProject" /> DTO using MessagePack.
    /// </summary>
    [GeneratedCode("Mycelium.SDK", "latest")]
    public sealed partial class FunctionalProjectMessagePackFormatter : MessagePackFormatterBase
    {
        /// <summary>Writes one DTO at the current position using the SDK wire layout.</summary>
        /// <param name="writer">The caller-owned writer.</param>
        /// <param name="dto">The DTO to serialize.</param>
        /// <param name="options">MessagePack settings, with the SDK resolver used for the DTO.</param>
        /// <exception cref="ArgumentNullException">The DTO or options are null.</exception>
        /// <exception cref="ArgumentException">The options require whole-message processing.</exception>
        /// <exception cref="MessagePackSerializationException">The DTO contains an invalid value or exceeds the depth limit.</exception>
        public void Serialize(ref MessagePackWriter writer, FunctionalProject dto, MessagePackSerializerOptions options)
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
        public FunctionalProject Deserialize(ref MessagePackReader reader, MessagePackSerializerOptions options)
        {
            return DataFormatterResolver.ReadDto<FunctionalProject>(ref reader, options);
        }
    }

    /// <summary>Implements the positional wire layout for FunctionalProject.</summary>
    /// <typeparam name="TWriteBuffer">The MessagePack output buffer.</typeparam>
    /// <typeparam name="TReadBuffer">The MessagePack input buffer.</typeparam>
    [GeneratedCode("Mycelium.SDK", "latest")]
    internal sealed partial class FunctionalProjectMessagePackFormatter<TWriteBuffer, TReadBuffer> : MessagePackFormatterBase<TWriteBuffer, TReadBuffer>, IMessagePackFormatter<TWriteBuffer, TReadBuffer, FunctionalProject>
    {
        /// <summary>The formatter for StringDictionary values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, Dictionary<string, string>> formatterForStringDictionary;

        /// <summary>The formatter for Guid values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, Guid> formatterForGuid;

        /// <summary>The formatter for ProjectLifecycleKind values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, ProjectLifecycleKind> formatterForProjectLifecycleKind;

        /// <summary>The formatter for ProjectMode values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, ProjectMode> formatterForProjectMode;

        /// <summary>The formatter for ProjectVisibility values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, ProjectVisibility> formatterForProjectVisibility;

        /// <summary>Resolves the nested formatters once for this buffer pair.</summary>
        /// <param name="resolver">The resolver that owns this formatter.</param>
        public override void Initialize(MessagePackFormatterResolver resolver)
        {
            base.Initialize(resolver);
            this.formatterForStringDictionary = resolver.GetFormatter<TWriteBuffer, TReadBuffer, Dictionary<string, string>>();
            this.formatterForGuid = resolver.GetFormatter<TWriteBuffer, TReadBuffer, Guid>();
            this.formatterForProjectLifecycleKind = resolver.GetFormatter<TWriteBuffer, TReadBuffer, ProjectLifecycleKind>();
            this.formatterForProjectMode = resolver.GetFormatter<TWriteBuffer, TReadBuffer, ProjectMode>();
            this.formatterForProjectVisibility = resolver.GetFormatter<TWriteBuffer, TReadBuffer, ProjectVisibility>();
        }

        /// <summary>
        /// Serializes an exact <see cref="FunctionalProject" /> DTO.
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
        public void Serialize(ref TWriteBuffer writer, ref SerializeState state, FunctionalProject dto)
        {
            if (dto == null)
            {
                throw new ArgumentNullException(nameof(dto));
            }

            writer.WriteArrayHeader(18);

            WriteNested(ref writer, ref state, this.formatterForGuid, dto.Id);
            if (dto.BranchRules == null)
            {
                writer.WriteNil();
            }
            else
            {
                writer.WriteArrayHeader(dto.BranchRules.Count);

                for (var i = 0; i < dto.BranchRules.Count; i++)
                {
                    WriteNested(ref writer, ref state, this.formatterForGuid, dto.BranchRules[i]);
                }
            }
            WriteNested(ref writer, ref state, this.formatterForGuid, dto.CreatedBy);
            this.WriteRoundTripDateTime(ref writer, ref state, dto.CreatedOn);
            WriteNested(ref writer, ref state, this.formatterForProjectMode, dto.CurrentMode);
            if (dto.Defines == null)
            {
                writer.WriteNil();
            }
            else
            {
                writer.WriteArrayHeader(dto.Defines.Count);

                for (var i = 0; i < dto.Defines.Count; i++)
                {
                    WriteNested(ref writer, ref state, this.formatterForGuid, dto.Defines[i]);
                }
            }
            this.WriteRequiredString(ref writer, ref state, dto.Description, "Description");
            WriteNested(ref writer, ref state, this.formatterForGuid, dto.EngineeringProjectId);
            if (dto.Involves == null)
            {
                writer.WriteNil();
            }
            else
            {
                writer.WriteArrayHeader(dto.Involves.Count);

                for (var i = 0; i < dto.Involves.Count; i++)
                {
                    WriteNested(ref writer, ref state, this.formatterForGuid, dto.Involves[i]);
                }
            }
            WriteNested(ref writer, ref state, this.formatterForProjectLifecycleKind, dto.Lifecycle);
            this.WriteRequiredString(ref writer, ref state, dto.Name, "Name");
            WriteNested(ref writer, ref state, this.formatterForGuid, dto.OwningOrganization);
            WriteNested(ref writer, ref state, this.formatterForGuid, dto.Policy);
            if (dto.Reviews == null)
            {
                writer.WriteNil();
            }
            else
            {
                writer.WriteArrayHeader(dto.Reviews.Count);

                for (var i = 0; i < dto.Reviews.Count; i++)
                {
                    WriteNested(ref writer, ref state, this.formatterForGuid, dto.Reviews[i]);
                }
            }
            if (dto.SharedPreferences == null)
            {
                writer.WriteNil();
            }
            else
            {
                WriteNested(ref writer, ref state, this.formatterForStringDictionary, dto.SharedPreferences);
            }
            WriteNested(ref writer, ref state, this.formatterForGuid, dto.UpdatedBy);
            this.WriteRoundTripDateTime(ref writer, ref state, dto.UpdatedOn);
            WriteNested(ref writer, ref state, this.formatterForProjectVisibility, dto.Visibility);
        }

        /// <summary>
        /// Deserializes an exact <see cref="FunctionalProject" /> DTO.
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
        public void Deserialize(ref TReadBuffer reader, ref DeserializeState state, ref FunctionalProject result)
        {
            if (reader.TryReadNil())
            {
                throw new MessagePackSerializationException("FunctionalProject may not be nil.");
            }

            var fieldCount = reader.ReadArrayHeader(ref state);

            if (fieldCount != 18)
            {
                throw new MessagePackSerializationException($"FunctionalProject contains {fieldCount} fields; exactly 18 fields are required.");
            }

            var dto = new FunctionalProject();

            dto.Id = ReadNested(ref reader, ref state, this.formatterForGuid);
            if (reader.TryReadNil())
            {
                dto.BranchRules = null;
            }
            else
            {
                var messagePackBranchRulesCount = reader.ReadArrayHeader(ref state);
                dto.BranchRules.Clear();

                if (dto.BranchRules.Capacity < messagePackBranchRulesCount)
                {
                    dto.BranchRules.Capacity = messagePackBranchRulesCount;
                }

                for (var i = 0; i < messagePackBranchRulesCount; i++)
                {
                    dto.BranchRules.Add(ReadNested(ref reader, ref state, this.formatterForGuid));
                }
            }
            dto.CreatedBy = ReadNested(ref reader, ref state, this.formatterForGuid);
            dto.CreatedOn = this.ReadRoundTripDateTime(ref reader, ref state, "CreatedOn");
            dto.CurrentMode = ReadNested(ref reader, ref state, this.formatterForProjectMode);
            if (reader.TryReadNil())
            {
                dto.Defines = null;
            }
            else
            {
                var messagePackDefinesCount = reader.ReadArrayHeader(ref state);
                dto.Defines.Clear();

                if (dto.Defines.Capacity < messagePackDefinesCount)
                {
                    dto.Defines.Capacity = messagePackDefinesCount;
                }

                for (var i = 0; i < messagePackDefinesCount; i++)
                {
                    dto.Defines.Add(ReadNested(ref reader, ref state, this.formatterForGuid));
                }
            }
            dto.Description = this.ReadRequiredString(ref reader, ref state, "Description");
            dto.EngineeringProjectId = ReadNested(ref reader, ref state, this.formatterForGuid);
            if (reader.TryReadNil())
            {
                dto.Involves = null;
            }
            else
            {
                var messagePackInvolvesCount = reader.ReadArrayHeader(ref state);
                dto.Involves.Clear();

                if (dto.Involves.Capacity < messagePackInvolvesCount)
                {
                    dto.Involves.Capacity = messagePackInvolvesCount;
                }

                for (var i = 0; i < messagePackInvolvesCount; i++)
                {
                    dto.Involves.Add(ReadNested(ref reader, ref state, this.formatterForGuid));
                }
            }
            dto.Lifecycle = ReadNested(ref reader, ref state, this.formatterForProjectLifecycleKind);
            dto.Name = this.ReadRequiredString(ref reader, ref state, "Name");
            dto.OwningOrganization = ReadNested(ref reader, ref state, this.formatterForGuid);
            dto.Policy = ReadNested(ref reader, ref state, this.formatterForGuid);
            if (reader.TryReadNil())
            {
                dto.Reviews = null;
            }
            else
            {
                var messagePackReviewsCount = reader.ReadArrayHeader(ref state);
                dto.Reviews.Clear();

                if (dto.Reviews.Capacity < messagePackReviewsCount)
                {
                    dto.Reviews.Capacity = messagePackReviewsCount;
                }

                for (var i = 0; i < messagePackReviewsCount; i++)
                {
                    dto.Reviews.Add(ReadNested(ref reader, ref state, this.formatterForGuid));
                }
            }
            if (reader.TryReadNil())
            {
                dto.SharedPreferences = null;
            }
            else
            {
                dto.SharedPreferences = ReadNested(ref reader, ref state, this.formatterForStringDictionary);
            }
            dto.UpdatedBy = ReadNested(ref reader, ref state, this.formatterForGuid);
            dto.UpdatedOn = this.ReadRoundTripDateTime(ref reader, ref state, "UpdatedOn");
            dto.Visibility = ReadNested(ref reader, ref state, this.formatterForProjectVisibility);

            result = dto;
        }
    }
}

// ------------------------------------------------------------------------------------------------
// --------THIS IS AN AUTOMATICALLY GENERATED FILE. ANY MANUAL CHANGES WILL BE OVERWRITTEN!--------
// ------------------------------------------------------------------------------------------------
