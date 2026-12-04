// ------------------------------------------------------------------------------------------------
//  <copyright file="SessionTestFixture.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.Tests.Dto
{
    using System;

    using Mycelium.SDK.DTO;

    [TestFixture]
    public class SessionTestFixture
    {
        [Test]
        public void VerifyThatConstructionKeepsTheAccountAndThePushAvailability()
        {
            var account = new User { Id = Guid.NewGuid() };

            var session = new Session(account, true);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(session.Account, Is.SameAs(account));
                Assert.That(session.PushAvailable, Is.True);
            }
        }

        [Test]
        public void VerifyThatConstructionRejectsANullAccount()
        {
            Assert.That(() => new Session(null, false), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("account"));
        }
    }
}
