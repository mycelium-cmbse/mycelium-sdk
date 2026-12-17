// ------------------------------------------------------------------------------------------------
//  <copyright file="OrganizationPolicyMessagePackFormatterTestFixture.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.Serializer.MessagePack.Tests.MessagePackFormatter
{
    using System;
    using System.Globalization;
    using System.Reflection;
    using System.Runtime.Versioning;

    using global::MessagePack;

    using Mycelium.SDK.DTO;
    using Mycelium.SDK.Serializer.MessagePack.Helpers;

    [TestFixture]
    public class OrganizationPolicyMessagePackFormatterTestFixture
    {
        [Test]
        public void VerifyThatFormatterSerializesTheApprovedPositionalMapping()
        {
            var dto = CreateOrganizationPolicy();
            var payload = MessagePackSerializer.Serialize(dto, DataFormatterResolver.Options);
            using var reader = new MessagePackReader(payload.AsMemory());

            Assert.That(reader.ReadArrayHeader(), Is.EqualTo(9));
            AssertGuid(reader.ReadBinary(), dto.Id);
            Assert.That(reader.ReadBoolean(), Is.EqualTo(dto.AllowProjectCreation));
            AssertGuid(reader.ReadBinary(), dto.CreatedBy);
            Assert.That(reader.ReadString(), Is.EqualTo(dto.CreatedOn.ToString("o", CultureInfo.InvariantCulture)));
            Assert.That(reader.ReadString(), Is.EqualTo("review"));
            Assert.That(reader.ReadBoolean(), Is.EqualTo(dto.GrantReadOnlyViewForAudit));
            AssertGuid(reader.ReadBinary(), dto.OwningOrganization);
            AssertGuid(reader.ReadBinary(), dto.UpdatedBy);
            Assert.That(reader.ReadString(), Is.EqualTo(dto.UpdatedOn.ToString("o", CultureInfo.InvariantCulture)));
            Assert.That(reader.End, Is.True);
        }

        [Test]
        public void VerifyThatFormatterDeserializesTheApprovedPositionalMapping()
        {
            var expected = CreateOrganizationPolicy();
            var payload = CreatePayload(expected);
            using var reader = new MessagePackReader(payload.AsMemory());
            var actual = MessagePackSerializer.Deserialize<OrganizationPolicy>(reader.ReadRaw(), DataFormatterResolver.Options);

            Assert.That(actual, Is.Not.Null);

            if (actual == null)
            {
                return;
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(actual.Id, Is.EqualTo(expected.Id));
                Assert.That(actual.AllowProjectCreation, Is.EqualTo(expected.AllowProjectCreation));
                Assert.That(actual.CreatedBy, Is.EqualTo(expected.CreatedBy));
                Assert.That(actual.CreatedOn, Is.EqualTo(expected.CreatedOn));
                Assert.That(actual.DefaultProjectLifecycleOnCreate, Is.EqualTo(expected.DefaultProjectLifecycleOnCreate));
                Assert.That(actual.GrantReadOnlyViewForAudit, Is.EqualTo(expected.GrantReadOnlyViewForAudit));
                Assert.That(actual.OwningOrganization, Is.EqualTo(expected.OwningOrganization));
                Assert.That(actual.UpdatedBy, Is.EqualTo(expected.UpdatedBy));
                Assert.That(actual.UpdatedOn, Is.EqualTo(expected.UpdatedOn));
                Assert.That(reader.End, Is.True);
            }
        }

        [Test]
        public void VerifyThatWholeValuesRoundTripEvenWhenRefBuffersAreIncompatible()
        {
            var sdk = typeof(Serializer).Assembly.GetCustomAttribute<TargetFrameworkAttribute>().FrameworkName;
            var messagePack = typeof(MessagePackSerializer).Assembly.GetCustomAttribute<TargetFrameworkAttribute>().FrameworkName;
            TestContext.Out.WriteLine($"Runtime: {Environment.Version}; SDK serializer: {sdk}; MessagePack: {messagePack}");

            var expected = CreateOrganizationPolicy();
            var bytes = MessagePackSerializer.Serialize(expected, DataFormatterResolver.Options);
            var actual = MessagePackSerializer.Deserialize<OrganizationPolicy>(bytes, DataFormatterResolver.Options);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(bytes, Is.EqualTo(CreatePayload(expected)), "Whole-value serialization must preserve the positional layout.");
                Assert.That(actual, Is.EqualTo(expected).UsingPropertiesComparer());
            }

            if (sdk == ".NETStandard,Version=v2.1" && messagePack.StartsWith(".NETCoreApp", StringComparison.Ordinal))
            {
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(() => WriteWithRefBuffer(expected), Throws.TypeOf<InvalidOperationException>().With.Message.Contains("Compatible"));
                    Assert.That(() => ReadWithRefBuffer(bytes), Throws.TypeOf<InvalidOperationException>().With.Message.Contains("Compatible"));
                }
            }
            else
            {
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(WriteWithRefBuffer(expected), Is.EqualTo(bytes), "The writer must emit the same array as the whole-value API.");
                    Assert.That(ReadWithRefBuffer(bytes), Is.EqualTo(expected).UsingPropertiesComparer());
                }
            }
        }

        private static byte[] WriteWithRefBuffer(OrganizationPolicy dto)
        {
            using var writer = new MessagePackWriter();
            writer.Serialize(dto, DataFormatterResolver.Options);
            return writer.ToArray();
        }

        private static OrganizationPolicy ReadWithRefBuffer(byte[] bytes)
        {
            using var reader = new MessagePackReader(bytes.AsMemory());
            return reader.Deserialize<OrganizationPolicy>(DataFormatterResolver.Options);
        }

        [Test]
        public void VerifyThatDirectFormattingConsumesExactlyOneValueAndPreservesTheWireLayout()
        {
            var dto = CreateOrganizationPolicy();
            var bytes = SerializeDirect(dto, MessagePackSerializerOptions.Default);
            var expected = CreatePayload(dto);
            var actual = DeserializeDirect(bytes, DataFormatterResolver.Options);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(bytes, Is.EqualTo(expected), "The direct formatter must write the same positional array as the v3 formatter.");
                Assert.That(actual, Is.EqualTo(dto).UsingPropertiesComparer());
            }
        }

        [Test]
        public void VerifyThatTheDirectFormatterRejectsMissingInputsAndRespectsTheDepthLimit()
        {
            var dto = CreateOrganizationPolicy();
            var bytes = CreatePayload(dto);
            var limited = MessagePackSerializerOptions.Default with { MaxDepth = 1 };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => SerializeDirect(null, DataFormatterResolver.Options), Throws.ArgumentNullException);
                Assert.That(() => SerializeDirect(dto, null), Throws.ArgumentNullException);
                Assert.That(() => DeserializeDirect(bytes, null), Throws.ArgumentNullException);
                Assert.That(() => SerializeDirect(dto, limited), Throws.TypeOf<MessagePackSerializationException>());
                Assert.That(() => DeserializeDirect(bytes, limited), Throws.TypeOf<MessagePackSerializationException>());
                Assert.That(() => DeserializeDirect([0xc0], DataFormatterResolver.Options), Throws.TypeOf<MessagePackSerializationException>());
            }
        }

        [Test]
        public void VerifyThatDirectFormattingRejectsWholeMessageFraming()
        {
            var dto = CreateOrganizationPolicy();
            var bytes = CreatePayload(dto);
            var framed = DataFormatterResolver.Options.WithFraming();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => SerializeDirect(dto, framed), Throws.ArgumentException);
                Assert.That(() => DeserializeDirect(bytes, framed), Throws.ArgumentException);
            }
        }

        private static byte[] SerializeDirect(OrganizationPolicy dto, MessagePackSerializerOptions options)
        {
            var writer = new MessagePackWriter();

            try
            {
                new OrganizationPolicyMessagePackFormatter().Serialize(ref writer, dto, options);
                return writer.ToArray();
            }
            finally
            {
                writer.Dispose();
            }
        }

        private static OrganizationPolicy DeserializeDirect(byte[] bytes, MessagePackSerializerOptions options)
        {
            byte[] sequence = [.. bytes, 42];
            var reader = new MessagePackReader(sequence.AsMemory());

            try
            {
                var dto = new OrganizationPolicyMessagePackFormatter().Deserialize(ref reader, options);
                Assert.That(reader.ReadInt32(), Is.EqualTo(42));
                return dto;
            }
            finally
            {
                reader.Dispose();
            }
        }

        private static OrganizationPolicy CreateOrganizationPolicy()
        {
            return new OrganizationPolicy
            {
                Id = Guid.Parse("50000000-0000-0000-0000-000000000001"),
                AllowProjectCreation = true,
                CreatedBy = Guid.Parse("50000000-0000-0000-0000-000000000002"),
                CreatedOn = new DateTime(2026, 9, 10, 11, 12, 13, DateTimeKind.Utc),
                DefaultProjectLifecycleOnCreate = ProjectLifecycleKind.Review,
                GrantReadOnlyViewForAudit = false,
                OwningOrganization = Guid.Parse("50000000-0000-0000-0000-000000000004"),
                UpdatedBy = Guid.Parse("50000000-0000-0000-0000-000000000003"),
                UpdatedOn = new DateTime(2026, 10, 11, 12, 13, 14, DateTimeKind.Utc)
            };
        }

        private static byte[] CreatePayload(OrganizationPolicy dto)
        {
            using var writer = new MessagePackWriter();

            writer.WriteArrayHeader(9);
            writer.WriteBinary(dto.Id.ToByteArray());
            writer.WriteBoolean(dto.AllowProjectCreation);
            writer.WriteBinary(dto.CreatedBy.ToByteArray());
            writer.WriteString(dto.CreatedOn.ToString("o", CultureInfo.InvariantCulture));
            writer.WriteString("review");
            writer.WriteBoolean(dto.GrantReadOnlyViewForAudit);
            writer.WriteBinary(dto.OwningOrganization.ToByteArray());
            writer.WriteBinary(dto.UpdatedBy.ToByteArray());
            writer.WriteString(dto.UpdatedOn.ToString("o", CultureInfo.InvariantCulture));

            return writer.ToArray();
        }

        private static void AssertGuid(byte[] bytes, Guid expected)
        {
            Assert.That(bytes, Is.Not.Null, "The Guid value was encoded as nil.");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(bytes, Has.Length.EqualTo(16));
                Assert.That(new Guid(bytes), Is.EqualTo(expected));
            }
        }
    }
}
