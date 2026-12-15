// ------------------------------------------------------------------------------------------------
//  <copyright file="StandardLibraryProjectTestFixture.cs" company="Starion Group S.A.">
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
    public class StandardLibraryProjectTestFixture
    {
        private const string Release = "2025-12";

        private static readonly string[] MissingTexts = [null, string.Empty, "   "];

        [Test]
        public void VerifyThatTheIdsDeriveFromTheLibraryNameAndTheRelease()
        {
            var kernelLibraries = new StandardLibraryProject(StandardLibraryNames.KernelLibraries, isMandatory: true);
            var systemsLibrary = new StandardLibraryProject(StandardLibraryNames.SystemsLibrary, isMandatory: false);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(kernelLibraries.Name, Is.EqualTo(StandardLibraryNames.KernelLibraries));
                Assert.That(kernelLibraries.IsMandatory, Is.True);
                Assert.That(kernelLibraries.Id, Is.EqualTo(new Guid("009b0b2d-11d6-5604-814a-9c9cf5aa2309")));
                Assert.That(kernelLibraries.DefaultBranchId, Is.EqualTo(new Guid("c2f2cd69-a329-5b70-9494-b97d0a33b512")));
                Assert.That(kernelLibraries.QueryCommitId(Release), Is.EqualTo(new Guid("c0e04e12-1133-5a6c-abb4-1c2d6ab9118a")));
                Assert.That(kernelLibraries.QueryTagId(Release), Is.EqualTo(new Guid("f3d1cbb0-5c50-587c-a5b7-32722c0bf5f6")));

                Assert.That(systemsLibrary.IsMandatory, Is.False);
                Assert.That(systemsLibrary.Id, Is.EqualTo(new Guid("4e02c92d-f822-5474-9607-5b508c1af4d7")));
                Assert.That(systemsLibrary.DefaultBranchId, Is.EqualTo(new Guid("da44b77d-391d-5433-93a7-60c610a594d8")));
                Assert.That(systemsLibrary.QueryCommitId(Release), Is.EqualTo(new Guid("0b6978ca-e455-5137-9841-6655a40a0547")));
                Assert.That(systemsLibrary.QueryTagId(Release), Is.EqualTo(new Guid("eb71e37e-9d56-56f6-93cb-db280d39abc7")));
            }
        }

        [TestCaseSource(nameof(MissingTexts))]
        public void VerifyThatAMissingNameOrReleaseIsRejected(string missingText)
        {
            var kernelLibraries = new StandardLibraryProject(StandardLibraryNames.KernelLibraries, isMandatory: true);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => new StandardLibraryProject(missingText, isMandatory: true),
                    Throws.ArgumentException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("name"));

                Assert.That(() => kernelLibraries.QueryCommitId(missingText), Throws.ArgumentException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("release"));
                Assert.That(() => kernelLibraries.QueryTagId(missingText), Throws.ArgumentException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("release"));
            }
        }
    }
}
