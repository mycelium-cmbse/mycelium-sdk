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

    using Package = SysML2.NET.Core.DTO.Kernel.Packages.Package;

    [TestFixture]
    public class ChangeSetTestFixture
    {
        [Test]
        public void VerifyThatANewChangeSetIsEmpty()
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
        public void VerifyThatDeletingAPutDistinguishesUpdatesFromCreations(bool exists, int expectedCount)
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
        public void VerifyThatRepeatedDeletionAndAReplacementPutKeepOneChange()
        {
            var id = Guid.NewGuid();
            var changes = new ChangeSet([id]);
            changes.Delete(id);
            changes.Delete(id);
            changes.Put(new ExternalData { Id = id });

            Assert.That(changes.Count, Is.EqualTo(1));
        }

        [Test]
        public void VerifyThatTheBaselineIsCopied()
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
        public void VerifyThatACancelledCreationStaysCancelledAfterRepeatedDeletionAndRecreation()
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
        public void VerifyThatChangeSetInstancesAreIndependent()
        {
            var first = new ChangeSet();
            var second = new ChangeSet();
            first.Put(new ExternalData { Id = Guid.NewGuid() });

            Assert.That(second.IsEmpty, Is.True);
        }

        [TestCase(true, 1)]
        [TestCase(false, 0)]
        public void VerifyThatCreationProvenanceComesFromTheBaselineRatherThanOperationOrder(bool exists, int expectedCount)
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
        public void VerifyThatNullArgumentsAreRejected()
        {
            var changes = new ChangeSet();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => new ChangeSet(null), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("existingIds"));
                Assert.That(() => changes.Put(null), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("data"));
            }
        }

        [Test]
        public void VerifyThatAnEmptyPutIdentityIsRejectedWithoutChangingPendingChanges()
        {
            var changes = new ChangeSet();
            changes.Delete(Guid.NewGuid());
            var data = new Package { ElementId = Guid.NewGuid().ToString() };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => changes.Put(data), Throws.TypeOf<ArgumentException>().With.Property("ParamName").EqualTo("data"));
                Assert.That(changes.Count, Is.EqualTo(1));
            }
        }

        [Test]
        public void VerifyThatAnEmptyDeletionIdentityIsRejectedWithoutChangingPendingChanges()
        {
            var changes = new ChangeSet();
            changes.Put(new ExternalData { Id = Guid.NewGuid() });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => changes.Delete(Guid.Empty), Throws.TypeOf<ArgumentException>().With.Property("ParamName").EqualTo("id"));
                Assert.That(changes.Count, Is.EqualTo(1));
            }
        }
    }
}
