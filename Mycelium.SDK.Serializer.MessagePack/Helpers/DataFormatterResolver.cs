// ------------------------------------------------------------------------------------------------
//  <copyright file="DataFormatterResolver.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.Serializer.MessagePack.Helpers
{
    using global::MessagePack;

    /// <summary>Resolves exact SDK wire types using the native cache for each buffer pair.</summary>
    public static class DataFormatterResolver
    {
        /// <summary>The shared resolver with no reflection or interface fallback.</summary>
        public static readonly MessagePackFormatterResolver Instance = new(new DataResolverGetFormatterHelper());

        /// <summary>The shared options for a single complete SDK envelope.</summary>
        public static readonly MessagePackSerializerOptions Options = new(Instance) { RejectTrailingData = true };

        /// <summary>Writes one DTO with the SDK resolver.</summary>
        /// <typeparam name="T">The exact DTO type.</typeparam>
        /// <param name="writer">The caller's writer.</param>
        /// <param name="dto">The DTO to encode.</param>
        /// <param name="options">The caller's settings.</param>
        /// <exception cref="ArgumentNullException">The DTO or options are null.</exception>
        /// <exception cref="ArgumentException">The options require whole-message processing.</exception>
        /// <exception cref="MessagePackSerializationException">The DTO cannot be encoded.</exception>
        internal static void WriteDto<T>(ref MessagePackWriter writer, T dto, MessagePackSerializerOptions options)
        {
            var settings = ForDto(options);
#if NETSTANDARD2_1
            // Only whole-value APIs can select compatible buffers for a portable formatter on a newer runtime.
            writer.WriteRaw(MessagePackSerializer.Serialize(dto, settings));
#else
            writer.Serialize(dto, settings);
#endif
        }

        /// <summary>Reads one DTO with the SDK resolver.</summary>
        /// <typeparam name="T">The exact DTO type.</typeparam>
        /// <param name="reader">The caller's reader.</param>
        /// <param name="options">The caller's settings.</param>
        /// <returns>The decoded DTO.</returns>
        /// <exception cref="ArgumentNullException">The options are null.</exception>
        /// <exception cref="ArgumentException">The options require whole-message processing.</exception>
        /// <exception cref="MessagePackSerializationException">The DTO cannot be decoded.</exception>
        internal static T ReadDto<T>(ref MessagePackReader reader, MessagePackSerializerOptions options)
        {
            var settings = ForDto(options);
#if NETSTANDARD2_1
            return MessagePackSerializer.Deserialize<T>(reader.ReadRaw(), settings);
#else
            return reader.Deserialize<T>(settings);
#endif
        }

        /// <summary>Uses the SDK's exact-type resolver for a directly invoked DTO formatter.</summary>
        /// <param name="options">The caller's settings.</param>
        /// <returns>Options for the SDK layout, preserving the caller's depth limit.</returns>
        /// <exception cref="ArgumentNullException">The options are null.</exception>
        /// <exception cref="ArgumentException">The options require whole-message processing.</exception>
        private static MessagePackSerializerOptions ForDto(MessagePackSerializerOptions options)
        {
            options = options ?? throw new ArgumentNullException(nameof(options));
            if (options.MessageProcessor != null)
            {
                throw new ArgumentException("A single DTO cannot use a whole-message processor.", nameof(options));
            }

            return options.Resolver == Instance ? options : options with { Resolver = Instance };
        }
    }
}
