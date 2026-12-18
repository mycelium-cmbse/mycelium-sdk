// ------------------------------------------------------------------------------------------------
//  <copyright file="MessagePackFormatterBaseTestFixture.cs" company="Starion Group S.A.">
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

    using global::MessagePack;

    [TestFixture]
    public sealed class MessagePackFormatterBaseTestFixture : MessagePackFormatterBase
    {
        [Test]
        public void VerifyThatDerivedFormattersCanWriteAndReadRequiredStringsAndTimestamps()
        {
            var timestamp = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc).AddTicks(1234567);
            var bytes = Encode("item", timestamp);
            using var expected = new MessagePackWriter();
            expected.WriteString("item");
            expected.WriteString(timestamp.ToString("o", CultureInfo.InvariantCulture));

            var decoded = Decode(bytes);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(bytes, Is.EqualTo(expected.ToArray()), "The protected helpers must preserve the positional string representation.");
                Assert.That(decoded.Name, Is.EqualTo("item"));
                Assert.That(decoded.Created, Is.EqualTo(timestamp));
                Assert.That(decoded.Created.Kind, Is.EqualTo(timestamp.Kind));
            }
        }

        [Test]
        public void VerifyThatDerivedFormattersRejectNullStringsAndInvalidTimestamps()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => Encode(null, DateTime.UnixEpoch), Throws.TypeOf<MessagePackSerializationException>());
                Assert.That(() => Decode([0xc0]), Throws.TypeOf<MessagePackSerializationException>());
                Assert.That(() => Decode([0xa0, 0xc0]), Throws.TypeOf<MessagePackSerializationException>());
                Assert.That(() => Decode([0xa0, 0xa0]), Throws.TypeOf<MessagePackSerializationException>());
            }
        }

        private static byte[] Encode(string name, DateTime created)
        {
            var writer = new MessagePackWriter();

            try
            {
                WriteRequiredString(ref writer, name, nameof(name));
                WriteRoundTripDateTime(ref writer, created);
                return writer.ToArray();
            }
            finally
            {
                writer.Dispose();
            }
        }

        private static (string Name, DateTime Created) Decode(byte[] bytes)
        {
            var reader = new MessagePackReader(bytes.AsMemory());

            try
            {
                return (ReadRequiredString(ref reader, "Name"), ReadRoundTripDateTime(ref reader, "Created"));
            }
            finally
            {
                reader.Dispose();
            }
        }
    }
}
