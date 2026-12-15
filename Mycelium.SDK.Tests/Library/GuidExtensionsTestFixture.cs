// ------------------------------------------------------------------------------------------------
//  <copyright file="GuidExtensionsTestFixture.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.Tests.Library
{
    using System;

    using Mycelium.SDK.Library;

    [TestFixture]
    public class GuidExtensionsTestFixture
    {
        [Test]
        public void VerifyThatTheScalarValuesUrlGivesTheElementIdOfTheOmgRelease()
        {
            var scalarValuesId = Guid.UrlNamespace.CreateNameBasedUuid("https://www.omg.org/spec/KerML/ScalarValues");

            Assert.That(scalarValuesId, Is.EqualTo(new Guid("40bb440c-5036-58e1-8675-5afccb8b8f1d")));
        }
    }
}
