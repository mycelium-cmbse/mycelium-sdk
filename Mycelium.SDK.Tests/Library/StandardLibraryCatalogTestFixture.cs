// ------------------------------------------------------------------------------------------------
//  <copyright file="StandardLibraryCatalogTestFixture.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.Tests.Library
{
    using System;
    using System.Linq;
    using System.Reflection;

    using Mycelium.SDK.Library;

    [TestFixture]
    public class StandardLibraryCatalogTestFixture
    {
        private static readonly string[] MandatoryNames = [StandardLibraryNames.KernelLibraries, StandardLibraryNames.SystemsLibrary];

        private StandardLibraryCatalog catalog;

        [SetUp]
        public void SetUp()
        {
            this.catalog = new StandardLibraryCatalog();
        }

        [Test]
        public void VerifyThatTheCatalogHoldsOneProjectPerStandardLibraryName()
        {
            var declaredNames = typeof(StandardLibraryNames).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(field => field.IsLiteral)
                .Select(field => (string)field.GetRawConstantValue())
                .ToArray();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(this.catalog.Projects.Select(project => project.Name), Is.EquivalentTo(declaredNames),
                    "Every StandardLibraryNames constant must have exactly one project in the catalog.");

                Assert.That(this.catalog.Projects.Select(project => project.Id), Is.Unique, "Two standard library projects share an id.");
            }
        }

        [Test]
        public void VerifyThatGetProjectsSplitsTheCatalogByTheMandatoryFlagWithTheMandatoryProjectsFirst()
        {
            var mandatoryProjects = this.catalog.GetProjects(isMandatory: true);
            var optionalProjects = this.catalog.GetProjects(isMandatory: false);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(mandatoryProjects.Select(project => project.Name), Is.EqualTo(MandatoryNames), "The mandatory projects differ.");
                Assert.That(optionalProjects.Select(project => project.IsMandatory), Has.All.False, "An optional project is mandatory.");

                Assert.That(mandatoryProjects.Concat(optionalProjects), Is.EqualTo(this.catalog.Projects),
                    "Projects must list the mandatory projects first, then the optional ones.");
            }
        }

        [Test]
        public void VerifyThatGetProjectFindsAProjectByItsExactName()
        {
            using (Assert.EnterMultipleScope())
            {
                foreach (var project in this.catalog.Projects)
                {
                    Assert.That(this.catalog.GetProject(project.Name), Is.SameAs(project), $"GetProject does not find '{project.Name}'.");
                }

                Assert.That(() => this.catalog.GetProject("kernel libraries"), Throws.ArgumentException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("name"));
                Assert.That(() => this.catalog.GetProject(null), Throws.ArgumentException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("name"));
            }
        }
    }
}
