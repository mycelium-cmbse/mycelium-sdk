// ------------------------------------------------------------------------------------------------
//  <copyright file="PayloadMessagePackFormatter.cs" company="Starion Group S.A.">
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

    /// <summary>
    /// Serializes and deserializes the positional MessagePack payload envelope.
    /// </summary>
    /// <typeparam name="TWriteBuffer">The MessagePack output buffer.</typeparam>
    /// <typeparam name="TReadBuffer">The MessagePack input buffer.</typeparam>
    [GeneratedCode("Mycelium.SDK", "latest")]
    internal sealed partial class PayloadMessagePackFormatter<TWriteBuffer, TReadBuffer> : MessagePackFormatterBase<TWriteBuffer, TReadBuffer>, IMessagePackFormatter<TWriteBuffer, TReadBuffer, Payload>
    {
        /// <summary>The formatter for BranchProtectionRule values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, BranchProtectionRule> formatterForBranchProtectionRule;

        /// <summary>The formatter for Comment values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, Comment> formatterForComment;

        /// <summary>The formatter for FunctionalProject values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, FunctionalProject> formatterForFunctionalProject;

        /// <summary>The formatter for FunctionalProjectPolicy values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, FunctionalProjectPolicy> formatterForFunctionalProjectPolicy;

        /// <summary>The formatter for Organization values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, Organization> formatterForOrganization;

        /// <summary>The formatter for OrganizationInvitation values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, OrganizationInvitation> formatterForOrganizationInvitation;

        /// <summary>The formatter for OrganizationMember values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, OrganizationMember> formatterForOrganizationMember;

        /// <summary>The formatter for OrganizationPolicy values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, OrganizationPolicy> formatterForOrganizationPolicy;

        /// <summary>The formatter for Ownership values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, Ownership> formatterForOwnership;

        /// <summary>The formatter for ProjectInvitation values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, ProjectInvitation> formatterForProjectInvitation;

        /// <summary>The formatter for ProjectMember values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, ProjectMember> formatterForProjectMember;

        /// <summary>The formatter for Reply values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, Reply> formatterForReply;

        /// <summary>The formatter for Review values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, Review> formatterForReview;

        /// <summary>The formatter for User values.</summary>
        private IMessagePackFormatter<TWriteBuffer, TReadBuffer, User> formatterForUser;

        /// <summary>Resolves the nested formatters once for this buffer pair.</summary>
        /// <param name="resolver">The resolver that owns this formatter.</param>
        public override void Initialize(MessagePackFormatterResolver resolver)
        {
            base.Initialize(resolver);
            this.formatterForBranchProtectionRule = resolver.GetFormatter<TWriteBuffer, TReadBuffer, BranchProtectionRule>();
            this.formatterForComment = resolver.GetFormatter<TWriteBuffer, TReadBuffer, Comment>();
            this.formatterForFunctionalProject = resolver.GetFormatter<TWriteBuffer, TReadBuffer, FunctionalProject>();
            this.formatterForFunctionalProjectPolicy = resolver.GetFormatter<TWriteBuffer, TReadBuffer, FunctionalProjectPolicy>();
            this.formatterForOrganization = resolver.GetFormatter<TWriteBuffer, TReadBuffer, Organization>();
            this.formatterForOrganizationInvitation = resolver.GetFormatter<TWriteBuffer, TReadBuffer, OrganizationInvitation>();
            this.formatterForOrganizationMember = resolver.GetFormatter<TWriteBuffer, TReadBuffer, OrganizationMember>();
            this.formatterForOrganizationPolicy = resolver.GetFormatter<TWriteBuffer, TReadBuffer, OrganizationPolicy>();
            this.formatterForOwnership = resolver.GetFormatter<TWriteBuffer, TReadBuffer, Ownership>();
            this.formatterForProjectInvitation = resolver.GetFormatter<TWriteBuffer, TReadBuffer, ProjectInvitation>();
            this.formatterForProjectMember = resolver.GetFormatter<TWriteBuffer, TReadBuffer, ProjectMember>();
            this.formatterForReply = resolver.GetFormatter<TWriteBuffer, TReadBuffer, Reply>();
            this.formatterForReview = resolver.GetFormatter<TWriteBuffer, TReadBuffer, Review>();
            this.formatterForUser = resolver.GetFormatter<TWriteBuffer, TReadBuffer, User>();
        }

        /// <summary>
        /// Serializes a payload with its creation time and every concrete-type group.
        /// </summary>
        /// <param name="writer">
        /// The writer that receives the payload.
        /// </param>
        /// <param name="payload">
        /// The payload to serialize.
        /// </param>
        /// <param name="state">The state of the current message.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="payload" /> or a group item is <see langword="null" />.
        /// </exception>
        /// <exception cref="MessagePackSerializationException">
        /// Thrown when a DTO contains a value that is invalid for its approved MessagePack representation.
        /// </exception>
        public void Serialize(ref TWriteBuffer writer, ref SerializeState state, Payload payload)
        {
            if (payload == null)
            {
                throw new ArgumentNullException(nameof(payload));
            }

            writer.WriteArrayHeader(15);
            this.WriteRoundTripDateTime(ref writer, ref state, payload.Created);

            writer.WriteArrayHeader(payload.BranchProtectionRule.Count);

            foreach (var dataItem in payload.BranchProtectionRule)
            {
                if (dataItem == null)
                {
                    throw new ArgumentNullException(nameof(payload), "A payload group contains a null DTO.");
                }

                WriteNested(ref writer, ref state, this.formatterForBranchProtectionRule, dataItem);
            }

            writer.WriteArrayHeader(payload.Comment.Count);

            foreach (var dataItem in payload.Comment)
            {
                if (dataItem == null)
                {
                    throw new ArgumentNullException(nameof(payload), "A payload group contains a null DTO.");
                }

                WriteNested(ref writer, ref state, this.formatterForComment, dataItem);
            }

            writer.WriteArrayHeader(payload.FunctionalProject.Count);

            foreach (var dataItem in payload.FunctionalProject)
            {
                if (dataItem == null)
                {
                    throw new ArgumentNullException(nameof(payload), "A payload group contains a null DTO.");
                }

                WriteNested(ref writer, ref state, this.formatterForFunctionalProject, dataItem);
            }

            writer.WriteArrayHeader(payload.FunctionalProjectPolicy.Count);

            foreach (var dataItem in payload.FunctionalProjectPolicy)
            {
                if (dataItem == null)
                {
                    throw new ArgumentNullException(nameof(payload), "A payload group contains a null DTO.");
                }

                WriteNested(ref writer, ref state, this.formatterForFunctionalProjectPolicy, dataItem);
            }

            writer.WriteArrayHeader(payload.Organization.Count);

            foreach (var dataItem in payload.Organization)
            {
                if (dataItem == null)
                {
                    throw new ArgumentNullException(nameof(payload), "A payload group contains a null DTO.");
                }

                WriteNested(ref writer, ref state, this.formatterForOrganization, dataItem);
            }

            writer.WriteArrayHeader(payload.OrganizationInvitation.Count);

            foreach (var dataItem in payload.OrganizationInvitation)
            {
                if (dataItem == null)
                {
                    throw new ArgumentNullException(nameof(payload), "A payload group contains a null DTO.");
                }

                WriteNested(ref writer, ref state, this.formatterForOrganizationInvitation, dataItem);
            }

            writer.WriteArrayHeader(payload.OrganizationMember.Count);

            foreach (var dataItem in payload.OrganizationMember)
            {
                if (dataItem == null)
                {
                    throw new ArgumentNullException(nameof(payload), "A payload group contains a null DTO.");
                }

                WriteNested(ref writer, ref state, this.formatterForOrganizationMember, dataItem);
            }

            writer.WriteArrayHeader(payload.OrganizationPolicy.Count);

            foreach (var dataItem in payload.OrganizationPolicy)
            {
                if (dataItem == null)
                {
                    throw new ArgumentNullException(nameof(payload), "A payload group contains a null DTO.");
                }

                WriteNested(ref writer, ref state, this.formatterForOrganizationPolicy, dataItem);
            }

            writer.WriteArrayHeader(payload.Ownership.Count);

            foreach (var dataItem in payload.Ownership)
            {
                if (dataItem == null)
                {
                    throw new ArgumentNullException(nameof(payload), "A payload group contains a null DTO.");
                }

                WriteNested(ref writer, ref state, this.formatterForOwnership, dataItem);
            }

            writer.WriteArrayHeader(payload.ProjectInvitation.Count);

            foreach (var dataItem in payload.ProjectInvitation)
            {
                if (dataItem == null)
                {
                    throw new ArgumentNullException(nameof(payload), "A payload group contains a null DTO.");
                }

                WriteNested(ref writer, ref state, this.formatterForProjectInvitation, dataItem);
            }

            writer.WriteArrayHeader(payload.ProjectMember.Count);

            foreach (var dataItem in payload.ProjectMember)
            {
                if (dataItem == null)
                {
                    throw new ArgumentNullException(nameof(payload), "A payload group contains a null DTO.");
                }

                WriteNested(ref writer, ref state, this.formatterForProjectMember, dataItem);
            }

            writer.WriteArrayHeader(payload.Reply.Count);

            foreach (var dataItem in payload.Reply)
            {
                if (dataItem == null)
                {
                    throw new ArgumentNullException(nameof(payload), "A payload group contains a null DTO.");
                }

                WriteNested(ref writer, ref state, this.formatterForReply, dataItem);
            }

            writer.WriteArrayHeader(payload.Review.Count);

            foreach (var dataItem in payload.Review)
            {
                if (dataItem == null)
                {
                    throw new ArgumentNullException(nameof(payload), "A payload group contains a null DTO.");
                }

                WriteNested(ref writer, ref state, this.formatterForReview, dataItem);
            }

            writer.WriteArrayHeader(payload.User.Count);

            foreach (var dataItem in payload.User)
            {
                if (dataItem == null)
                {
                    throw new ArgumentNullException(nameof(payload), "A payload group contains a null DTO.");
                }

                WriteNested(ref writer, ref state, this.formatterForUser, dataItem);
            }

        }

        /// <summary>
        /// Deserializes a payload with its creation time and every concrete-type group.
        /// </summary>
        /// <param name="reader">
        /// The reader from which the payload is deserialized.
        /// </param>
        /// <param name="state">The state of the current message.</param>
        /// <param name="result">The decoded value.</param>
        /// <exception cref="MessagePackSerializationException">
        /// Thrown when the envelope is nil, has an incorrect field count, contains an invalid creation time
        /// or DTO value, or contains a null DTO item.
        /// </exception>
        public void Deserialize(ref TReadBuffer reader, ref DeserializeState state, ref Payload result)
        {
            if (reader.TryReadNil())
            {
                throw new MessagePackSerializationException("The MessagePack payload may not be nil.");
            }

            var fieldCount = reader.ReadArrayHeader(ref state);

            if (fieldCount != 15)
            {
                throw new MessagePackSerializationException($"The payload contains {fieldCount} fields; exactly 15 fields are required.");
            }

            var payload = new Payload
            {
                Created = this.ReadRoundTripDateTime(ref reader, ref state, "Payload.Created")
            };

            var branchProtectionRuleCount = reader.ReadArrayHeader(ref state);

            for (var index = 0; index < branchProtectionRuleCount; index++)
            {
                var dataItem = ReadNested(ref reader, ref state, this.formatterForBranchProtectionRule);

                if (dataItem == null)
                {
                    throw new MessagePackSerializationException("The BranchProtectionRule group contains a null DTO.");
                }

                payload.BranchProtectionRule.Add(dataItem);
            }

            var commentCount = reader.ReadArrayHeader(ref state);

            for (var index = 0; index < commentCount; index++)
            {
                var dataItem = ReadNested(ref reader, ref state, this.formatterForComment);

                if (dataItem == null)
                {
                    throw new MessagePackSerializationException("The Comment group contains a null DTO.");
                }

                payload.Comment.Add(dataItem);
            }

            var functionalProjectCount = reader.ReadArrayHeader(ref state);

            for (var index = 0; index < functionalProjectCount; index++)
            {
                var dataItem = ReadNested(ref reader, ref state, this.formatterForFunctionalProject);

                if (dataItem == null)
                {
                    throw new MessagePackSerializationException("The FunctionalProject group contains a null DTO.");
                }

                payload.FunctionalProject.Add(dataItem);
            }

            var functionalProjectPolicyCount = reader.ReadArrayHeader(ref state);

            for (var index = 0; index < functionalProjectPolicyCount; index++)
            {
                var dataItem = ReadNested(ref reader, ref state, this.formatterForFunctionalProjectPolicy);

                if (dataItem == null)
                {
                    throw new MessagePackSerializationException("The FunctionalProjectPolicy group contains a null DTO.");
                }

                payload.FunctionalProjectPolicy.Add(dataItem);
            }

            var organizationCount = reader.ReadArrayHeader(ref state);

            for (var index = 0; index < organizationCount; index++)
            {
                var dataItem = ReadNested(ref reader, ref state, this.formatterForOrganization);

                if (dataItem == null)
                {
                    throw new MessagePackSerializationException("The Organization group contains a null DTO.");
                }

                payload.Organization.Add(dataItem);
            }

            var organizationInvitationCount = reader.ReadArrayHeader(ref state);

            for (var index = 0; index < organizationInvitationCount; index++)
            {
                var dataItem = ReadNested(ref reader, ref state, this.formatterForOrganizationInvitation);

                if (dataItem == null)
                {
                    throw new MessagePackSerializationException("The OrganizationInvitation group contains a null DTO.");
                }

                payload.OrganizationInvitation.Add(dataItem);
            }

            var organizationMemberCount = reader.ReadArrayHeader(ref state);

            for (var index = 0; index < organizationMemberCount; index++)
            {
                var dataItem = ReadNested(ref reader, ref state, this.formatterForOrganizationMember);

                if (dataItem == null)
                {
                    throw new MessagePackSerializationException("The OrganizationMember group contains a null DTO.");
                }

                payload.OrganizationMember.Add(dataItem);
            }

            var organizationPolicyCount = reader.ReadArrayHeader(ref state);

            for (var index = 0; index < organizationPolicyCount; index++)
            {
                var dataItem = ReadNested(ref reader, ref state, this.formatterForOrganizationPolicy);

                if (dataItem == null)
                {
                    throw new MessagePackSerializationException("The OrganizationPolicy group contains a null DTO.");
                }

                payload.OrganizationPolicy.Add(dataItem);
            }

            var ownershipCount = reader.ReadArrayHeader(ref state);

            for (var index = 0; index < ownershipCount; index++)
            {
                var dataItem = ReadNested(ref reader, ref state, this.formatterForOwnership);

                if (dataItem == null)
                {
                    throw new MessagePackSerializationException("The Ownership group contains a null DTO.");
                }

                payload.Ownership.Add(dataItem);
            }

            var projectInvitationCount = reader.ReadArrayHeader(ref state);

            for (var index = 0; index < projectInvitationCount; index++)
            {
                var dataItem = ReadNested(ref reader, ref state, this.formatterForProjectInvitation);

                if (dataItem == null)
                {
                    throw new MessagePackSerializationException("The ProjectInvitation group contains a null DTO.");
                }

                payload.ProjectInvitation.Add(dataItem);
            }

            var projectMemberCount = reader.ReadArrayHeader(ref state);

            for (var index = 0; index < projectMemberCount; index++)
            {
                var dataItem = ReadNested(ref reader, ref state, this.formatterForProjectMember);

                if (dataItem == null)
                {
                    throw new MessagePackSerializationException("The ProjectMember group contains a null DTO.");
                }

                payload.ProjectMember.Add(dataItem);
            }

            var replyCount = reader.ReadArrayHeader(ref state);

            for (var index = 0; index < replyCount; index++)
            {
                var dataItem = ReadNested(ref reader, ref state, this.formatterForReply);

                if (dataItem == null)
                {
                    throw new MessagePackSerializationException("The Reply group contains a null DTO.");
                }

                payload.Reply.Add(dataItem);
            }

            var reviewCount = reader.ReadArrayHeader(ref state);

            for (var index = 0; index < reviewCount; index++)
            {
                var dataItem = ReadNested(ref reader, ref state, this.formatterForReview);

                if (dataItem == null)
                {
                    throw new MessagePackSerializationException("The Review group contains a null DTO.");
                }

                payload.Review.Add(dataItem);
            }

            var userCount = reader.ReadArrayHeader(ref state);

            for (var index = 0; index < userCount; index++)
            {
                var dataItem = ReadNested(ref reader, ref state, this.formatterForUser);

                if (dataItem == null)
                {
                    throw new MessagePackSerializationException("The User group contains a null DTO.");
                }

                payload.User.Add(dataItem);
            }

            result = payload;
        }
    }
}

// ------------------------------------------------------------------------------------------------
// --------THIS IS AN AUTOMATICALLY GENERATED FILE. ANY MANUAL CHANGES WILL BE OVERWRITTEN!--------
// ------------------------------------------------------------------------------------------------
