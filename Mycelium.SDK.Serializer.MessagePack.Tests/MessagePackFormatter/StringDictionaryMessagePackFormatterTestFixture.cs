// ------------------------------------------------------------------------------------------------
//  <copyright file="StringDictionaryMessagePackFormatterTestFixture.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.Serializer.MessagePack.Tests.MessagePackFormatter
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    using global::MessagePack;

    using Mycelium.SDK.Serializer.MessagePack.Helpers;

    [TestFixture]
    public class StringDictionaryMessagePackFormatterTestFixture
    {
        [Test]
        public void VerifyThatEmptyDictionaryRoundTripsAsAnEmptyOrdinalMap()
        {
            var payload = Serialize([]);
            using var reader = new MessagePackReader(payload.AsMemory());
            var actual = Deserialize(payload);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(reader.ReadMapHeader(), Is.Zero);
                Assert.That(reader.End, Is.True);
                Assert.That(actual, Is.Empty);
                Assert.That(actual.Comparer, Is.SameAs(StringComparer.Ordinal));
            }
        }

        [Test]
        public void VerifyThatEntriesRoundTripWithoutChangingTheDictionaryOrItsOrder()
        {
            var expected = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["z"] = "last",
                ["a"] = "lowercase",
                ["A"] = "uppercase",
                [""] = "",
                ["é"] = "value with spaces"
            };
            var originalEntries = expected.ToArray();
            var payload = Serialize(expected);
            using var reader = new MessagePackReader(payload.AsMemory());

            Assert.That(reader.ReadMapHeader(), Is.EqualTo(originalEntries.Length));

            foreach (var entry in originalEntries)
            {
                var actualKey = reader.ReadString();
                var actualValue = reader.ReadString();

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(actualKey, Is.EqualTo(entry.Key));

                    Assert.That(actualValue, Is.EqualTo(entry.Value));
                }
            }

            var actual = Deserialize(payload);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(reader.End, Is.True);
                Assert.That(expected.ToArray(), Is.EqualTo(originalEntries));
                Assert.That(actual.ToArray(), Is.EqualTo(originalEntries));
                Assert.That(actual.Comparer, Is.SameAs(StringComparer.Ordinal));
                Assert.That(actual["a"], Is.EqualTo("lowercase"));
                Assert.That(actual["A"], Is.EqualTo("uppercase"));
            }
        }

        [Test]
        public void Verify_that_null_serialization_input_and_values_are_rejected()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => Serialize(null), Throws.TypeOf<MessagePackSerializationException>());
                Assert.That(() => Serialize(new Dictionary<string, string> { ["key"] = null }), Throws.TypeOf<MessagePackSerializationException>());
            }
        }

        [TestCase("C0")]
        [TestCase("90")]
        [TestCase("01")]
        [TestCase("A0")]
        [TestCase("81C0A176")]
        [TestCase("81A16BC0")]
        [TestCase("8101A176")]
        [TestCase("81A16B01")]
        [TestCase("82A16BA161A16BA162")]
        public void Verify_that_nil_non_maps_invalid_entries_and_duplicate_keys_are_rejected(string hex)
        {
            Assert.That(() => Deserialize(Convert.FromHexString(hex)), Throws.TypeOf<MessagePackSerializationException>());
        }

        private static byte[] Serialize(Dictionary<string, string> value) => MessagePackSerializer.Serialize(value, DataFormatterResolver.Options);

        private static Dictionary<string, string> Deserialize(byte[] payload)
        {
            return MessagePackSerializer.Deserialize<Dictionary<string, string>>(payload, DataFormatterResolver.Options);
        }
    }
}
