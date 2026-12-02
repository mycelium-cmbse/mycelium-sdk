// ------------------------------------------------------------------------------------------------
//  <copyright file="ReplySerializer.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

// ------------------------------------------------------------------------------------------------
// --------THIS IS AN AUTOMATICALLY GENERATED FILE. ANY MANUAL CHANGES WILL BE OVERWRITTEN!--------
// ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.Serializer.Json
{
    using System;
    using System.CodeDom.Compiler;
    using System.Text.Json;

    using Mycelium.SDK.DTO;

    /// <summary>
    /// Serializes an exact <see cref="Reply" /> DTO.
    /// </summary>
    [GeneratedCode("Mycelium.SDK", "latest")]
    internal static class ReplySerializer
    {
        /// <summary>
        /// Serializes an exact <see cref="Reply" /> instance.
        /// </summary>
        /// <param name="obj">
        /// The exact concrete DTO to serialize.
        /// </param>
        /// <param name="writer">
        /// The JSON writer that receives the serialized object.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="obj" /> or <paramref name="writer" /> is
        /// <see langword="null" />.
        /// </exception>
        /// <exception cref="NotSupportedException">
        /// Thrown when <paramref name="obj" /> is not an exact
        /// <see cref="Reply" /> instance.
        /// </exception>
        internal static void Serialize(object obj, Utf8JsonWriter writer)
        {
            if (obj == null)
            {
                throw new ArgumentNullException(nameof(obj));
            }

            if (writer == null)
            {
                throw new ArgumentNullException(nameof(writer));
            }

            if (obj.GetType() != typeof(Reply))
            {
                throw new NotSupportedException($"Runtime DTO type '{obj.GetType().FullName}' is not supported by ReplySerializer.");
            }

            var dto = (Reply)obj;

            writer.WriteStartObject();
            writer.WriteString("@type"u8, "Reply"u8);
            writer.WriteString("@id"u8, dto.Id);
            writer.WritePropertyName("content"u8);
            writer.WriteStringValue(dto.Content);
            writer.WritePropertyName("createdBy"u8);
            writer.WriteStringValue(dto.CreatedBy);
            writer.WritePropertyName("createdOn"u8);
            writer.WriteStringValue(dto.CreatedOn.ToString("o", System.Globalization.CultureInfo.InvariantCulture));
            writer.WritePropertyName("owningComment"u8);
            writer.WriteStringValue(dto.OwningComment);
            writer.WritePropertyName("quotes"u8);
            if (dto.Quotes.HasValue)
            {
                writer.WriteStringValue(dto.Quotes.Value);
            }
            else
            {
                writer.WriteNullValue();
            }
            writer.WritePropertyName("updatedBy"u8);
            writer.WriteStringValue(dto.UpdatedBy);
            writer.WritePropertyName("updatedOn"u8);
            writer.WriteStringValue(dto.UpdatedOn.ToString("o", System.Globalization.CultureInfo.InvariantCulture));
            writer.WriteEndObject();
        }
    }
}

// ------------------------------------------------------------------------------------------------
// --------THIS IS AN AUTOMATICALLY GENERATED FILE. ANY MANUAL CHANGES WILL BE OVERWRITTEN!--------
// ------------------------------------------------------------------------------------------------
