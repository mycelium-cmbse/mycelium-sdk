// ------------------------------------------------------------------------------------------------
//  <copyright file="UriMessagePackFormatterTestFixture.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.Serializer.MessagePack.Tests.MessagePackFormatter
{
    using System;

    using global::MessagePack;

    using Mycelium.SDK.Serializer.MessagePack.Helpers;

    [TestFixture]
    public class UriMessagePackFormatterTestFixture
    {
        [TestCase("https://EXAMPLE.com:443/a%2Fb?x=one%20two#part", true)]
        [TestCase("../models/item?version=1", false)]
        [TestCase("", false)]
        public void VerifyThatRelativeAndAbsoluteUrisPreserveTheirOriginalStrings(string text, bool absolute)
        {
            var expected = new Uri(text, UriKind.RelativeOrAbsolute);
            var payload = Serialize(expected);
            using var reader = new MessagePackReader(payload.AsMemory());
            var actual = Deserialize(payload);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(reader.ReadString(), Is.EqualTo(text));
                Assert.That(reader.End, Is.True);
                Assert.That(actual.OriginalString, Is.EqualTo(text));
                Assert.That(actual.IsAbsoluteUri, Is.EqualTo(absolute));
            }
        }

        [Test]
        public void Verify_that_null_serialization_input_is_rejected()
        {
            Assert.That(() => Serialize(null), Throws.TypeOf<MessagePackSerializationException>());
        }

        [TestCase("C0")]
        [TestCase("01")]
        [TestCase("C3")]
        [TestCase("90")]
        public void Verify_that_nil_and_non_string_input_are_rejected(string hex)
        {
            Assert.That(() => Deserialize(Convert.FromHexString(hex)), Throws.TypeOf<MessagePackSerializationException>());
        }

        [Test]
        public void Verify_that_invalid_uri_strings_are_rejected()
        {
            var payload = MessagePackSerializer.Serialize("http://[invalid");

            Assert.That(() => Deserialize(payload), Throws.TypeOf<MessagePackSerializationException>());
        }

        private static byte[] Serialize(Uri value) => MessagePackSerializer.Serialize(value, DataFormatterResolver.Options);

        private static Uri Deserialize(byte[] payload)
        {
            return MessagePackSerializer.Deserialize<Uri>(payload, DataFormatterResolver.Options);
        }
    }
}
