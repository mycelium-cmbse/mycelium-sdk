// ------------------------------------------------------------------------------------------------
//  <copyright file="DataResolverGetFormatterHelper.cs" company="Starion Group S.A.">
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
    using System.Collections.Generic;

    using global::MessagePack;
    using global::MessagePack.Formatters;

    using Mycelium.SDK.DTO;

    using SerializerFoundation;

    /// <summary>Creates formatters for the exact types in the SDK wire contract.</summary>
    [GeneratedCode("Mycelium.SDK", "latest")]
    internal sealed partial class DataResolverGetFormatterHelper : MessagePackFormatterFactory
    {
        /// <summary>Creates the requested formatter for the resolver's buffer pair.</summary>
        /// <typeparam name="TWriteBuffer">The output buffer.</typeparam>
        /// <typeparam name="TReadBuffer">The input buffer.</typeparam>
        /// <param name="type">The exact value type to resolve.</param>
        /// <returns>A formatter for the requested type.</returns>
        /// <exception cref="NotSupportedException">The type is outside the SDK wire contract.</exception>
#if NET9_0_OR_GREATER
        public override object CreateFormatter<TWriteBuffer, TReadBuffer>(Type type)
#else
        public object CreateFormatter<TWriteBuffer, TReadBuffer>(Type type)
            where TWriteBuffer : struct, IWriteBuffer
            where TReadBuffer : struct, IReadBuffer
#endif
        {
            if (type == typeof(Payload))
            {
                return new PayloadMessagePackFormatter<TWriteBuffer, TReadBuffer>();
            }

            if (type == typeof(string))
            {
                return new StringFormatter<TWriteBuffer, TReadBuffer>();
            }

            if (type == typeof(Guid))
            {
                return new GuidMessagePackFormatter<TWriteBuffer, TReadBuffer>();
            }

            if (type == typeof(Uri))
            {
                return new UriMessagePackFormatter<TWriteBuffer, TReadBuffer>();
            }

            if (type == typeof(Dictionary<string, string>))
            {
                return new StringDictionaryMessagePackFormatter<TWriteBuffer, TReadBuffer>();
            }

            if (type == typeof(BranchProtectionRule))
            {
                return new BranchProtectionRuleMessagePackFormatter<TWriteBuffer, TReadBuffer>();
            }

            if (type == typeof(Comment))
            {
                return new CommentMessagePackFormatter<TWriteBuffer, TReadBuffer>();
            }

            if (type == typeof(FunctionalProject))
            {
                return new FunctionalProjectMessagePackFormatter<TWriteBuffer, TReadBuffer>();
            }

            if (type == typeof(FunctionalProjectPolicy))
            {
                return new FunctionalProjectPolicyMessagePackFormatter<TWriteBuffer, TReadBuffer>();
            }

            if (type == typeof(Organization))
            {
                return new OrganizationMessagePackFormatter<TWriteBuffer, TReadBuffer>();
            }

            if (type == typeof(OrganizationInvitation))
            {
                return new OrganizationInvitationMessagePackFormatter<TWriteBuffer, TReadBuffer>();
            }

            if (type == typeof(OrganizationMember))
            {
                return new OrganizationMemberMessagePackFormatter<TWriteBuffer, TReadBuffer>();
            }

            if (type == typeof(OrganizationPolicy))
            {
                return new OrganizationPolicyMessagePackFormatter<TWriteBuffer, TReadBuffer>();
            }

            if (type == typeof(Ownership))
            {
                return new OwnershipMessagePackFormatter<TWriteBuffer, TReadBuffer>();
            }

            if (type == typeof(ProjectInvitation))
            {
                return new ProjectInvitationMessagePackFormatter<TWriteBuffer, TReadBuffer>();
            }

            if (type == typeof(ProjectMember))
            {
                return new ProjectMemberMessagePackFormatter<TWriteBuffer, TReadBuffer>();
            }

            if (type == typeof(Reply))
            {
                return new ReplyMessagePackFormatter<TWriteBuffer, TReadBuffer>();
            }

            if (type == typeof(Review))
            {
                return new ReviewMessagePackFormatter<TWriteBuffer, TReadBuffer>();
            }

            if (type == typeof(User))
            {
                return new UserMessagePackFormatter<TWriteBuffer, TReadBuffer>();
            }

            if (type == typeof(ActivationStatus))
            {
                return new ActivationStatusMessagePackFormatter<TWriteBuffer, TReadBuffer>();
            }

            if (type == typeof(CommentStatus))
            {
                return new CommentStatusMessagePackFormatter<TWriteBuffer, TReadBuffer>();
            }

            if (type == typeof(InvitationStatus))
            {
                return new InvitationStatusMessagePackFormatter<TWriteBuffer, TReadBuffer>();
            }

            if (type == typeof(OrganizationMembershipRole))
            {
                return new OrganizationMembershipRoleMessagePackFormatter<TWriteBuffer, TReadBuffer>();
            }

            if (type == typeof(ProjectLifecycleKind))
            {
                return new ProjectLifecycleKindMessagePackFormatter<TWriteBuffer, TReadBuffer>();
            }

            if (type == typeof(ProjectMemberRole))
            {
                return new ProjectMemberRoleMessagePackFormatter<TWriteBuffer, TReadBuffer>();
            }

            if (type == typeof(ProjectMode))
            {
                return new ProjectModeMessagePackFormatter<TWriteBuffer, TReadBuffer>();
            }

            if (type == typeof(ProjectVisibility))
            {
                return new ProjectVisibilityMessagePackFormatter<TWriteBuffer, TReadBuffer>();
            }

            if (type == typeof(ReviewStatus))
            {
                return new ReviewStatusMessagePackFormatter<TWriteBuffer, TReadBuffer>();
            }

            throw new NotSupportedException($"No MessagePack formatter is registered for exact type '{type.FullName}'.");
        }
    }
}

// ------------------------------------------------------------------------------------------------
// --------THIS IS AN AUTOMATICALLY GENERATED FILE. ANY MANUAL CHANGES WILL BE OVERWRITTEN!--------
// ------------------------------------------------------------------------------------------------
