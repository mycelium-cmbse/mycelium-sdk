// ------------------------------------------------------------------------------------------------
//  <copyright file="ChangeSetTestFixture.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.REST.Tests
{
    using System;
    using System.Collections.Generic;

    using SysML2.NET.PIM.DTO;

    [TestFixture]
    public class ChangeSetTestFixture
    {
        [Test]
        public void VerifyNewSetIsEmpty()
        {
            var changes = new ChangeSet();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(changes.Count, Is.Zero);
                Assert.That(changes.IsEmpty, Is.True);
            }
        }

        [TestCase(true, 1)]
        [TestCase(false, 0)]
        public void VerifyDeleteAfterPutDistinguishesUpdatesFromCreations(bool exists, int expectedCount)
        {
            var id = Guid.NewGuid();
            var changes = new ChangeSet(exists ? [id] : []);
            changes.Put(new ExternalData { Id = id });
            changes.Put(new ExternalData { Id = id });

            Assert.That(changes.Count, Is.EqualTo(1));

            changes.Delete(id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(changes.Count, Is.EqualTo(expectedCount));
                Assert.That(changes.IsEmpty, exists ? Is.False : Is.True);
            }
        }

        [Test]
        public void VerifyDeleteIsIdempotentAndPutReplacesDeletion()
        {
            var id = Guid.NewGuid();
            var changes = new ChangeSet([id]);
            changes.Delete(id);
            changes.Delete(id);
            changes.Put(new ExternalData { Id = id });

            Assert.That(changes.Count, Is.EqualTo(1));
        }

        [Test]
        public void VerifyBaselineIsCopied()
        {
            var id = Guid.NewGuid();
            var baseline = new List<Guid> { id };
            var changes = new ChangeSet(baseline);
            baseline.Clear();
            changes.Put(new ExternalData { Id = id });
            changes.Delete(id);

            Assert.That(changes.Count, Is.EqualTo(1));
        }

        [Test]
        public void VerifyCancelledCreationStaysCancelledAfterRepeatedDeletionAndRecreation()
        {
            var id = Guid.NewGuid();
            var changes = new ChangeSet();
            changes.Put(new ExternalData { Id = id });
            changes.Delete(id);
            changes.Delete(id);

            Assert.That(changes.IsEmpty, Is.True);

            changes.Put(new ExternalData { Id = id });
            changes.Delete(id);

            Assert.That(changes.IsEmpty, Is.True);
        }

        [Test]
        public void VerifyInstancesAreIndependent()
        {
            var first = new ChangeSet();
            var second = new ChangeSet();
            first.Put(new ExternalData { Id = Guid.NewGuid() });

            Assert.That(second.IsEmpty, Is.True);
        }

        [TestCase(true, 1)]
        [TestCase(false, 0)]
        public void VerifyCreationProvenanceComesFromTheBaselineRatherThanOperationOrder(bool exists, int expectedCount)
        {
            var id = Guid.NewGuid();
            var changes = new ChangeSet(exists ? [id] : []);
            changes.Delete(id);
            changes.Put(new ExternalData { Id = id });
            changes.Delete(id);
            changes.Delete(id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(changes.Count, Is.EqualTo(expectedCount));
                Assert.That(changes.IsEmpty, exists ? Is.False : Is.True);
            }
        }

        [Test]
        public void VerifyNullArgumentsAreRejected()
        {
            var changes = new ChangeSet();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => new ChangeSet(null), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("existingIds"));
                Assert.That(() => changes.Put(null), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("data"));
            }
        }
    }
}
