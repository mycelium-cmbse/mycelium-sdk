// ------------------------------------------------------------------------------------------------
//  <copyright file="UmlRepositoryGeneratorTestFixture.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.CodeGenerator.Tests.Generators.UmlHandleBarsGenerators
{
    using Mycelium.SDK.CodeGenerator.Extensions;
    using Mycelium.SDK.CodeGenerator.Generators.UmlHandleBarsGenerators;
    using Mycelium.SDK.CodeGenerator.Tests.Expected;

    using uml4net.Extensions;
    using uml4net.StructuredClassifiers;

    [TestFixture]
    public class UmlRepositoryGeneratorTestFixture
    {
        private const string RepositoryProviderFileName = "RepositoryProvider.cs";

        private HashSet<string> abstractClassNames;

        private DirectoryInfo expectedDirectory;

        private DirectoryInfo stagingDirectory;

        [OneTimeSetUp]
        public async Task OneTimeSetUp()
        {
            this.expectedDirectory = new DirectoryInfo(Path.Combine(TestContext.CurrentContext.TestDirectory, "Expected", "UML", "AutoGenRepositories"));

            this.stagingDirectory = new DirectoryInfo(Path.Combine(TestContext.CurrentContext.TestDirectory, "UML", "_Mycelium.Fabric.AutoGenRepositories"));

            if (this.stagingDirectory.Exists)
            {
                this.stagingDirectory.Delete(true);
            }

            var xmiReaderResult = GeneratorSetupFixture.ReadFunctionalData();

            this.abstractClassNames = GeneratorSetupFixture.QueryFunctionalDataPackage(xmiReaderResult).QueryPackages()
                .SelectMany(package => package.PackagedElement.OfType<IClass>())
                .Where(umlClass => umlClass.IsAbstract)
                .Select(umlClass => umlClass.Name)
                .ToHashSet(StringComparer.Ordinal);

            await new UmlRepositoryGenerator().GenerateAsync(xmiReaderResult, this.stagingDirectory);
        }

        [Test]
        public void VerifyThatEveryAbstractClassGetsOneRepositoryAndTheProviderIsGenerated()
        {
            var expectedFileNames = this.abstractClassNames
                .Select(className => $"{className}TypeRepository.cs")
                .Append(RepositoryProviderFileName)
                .OrderBy(fileName => fileName, StringComparer.Ordinal)
                .ToArray();

            var stagedFileNames = GeneratedOutput.QueryRelativeFileNames(this.stagingDirectory);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(this.abstractClassNames, Has.Count.EqualTo(4), "The 0.5.0 model declares 4 abstract classes.");
                Assert.That(stagedFileNames, Is.EqualTo(expectedFileNames), "Every abstract class, and no concrete class, must get exactly one repository, beside the provider.");
            }
        }

        [Test]
        [Category("Expected")]
        public async Task VerifyThatRepresentativeRepositoriesMatchTheirGoldens()
        {
            Assert.That(this.expectedDirectory.Exists, Is.True, "The representative repository golden directory Expected/UML/AutoGenRepositories is missing.");

            if (!this.expectedDirectory.Exists)
            {
                return;
            }

            var expectedFileNames = new RepresentativeClasses()
                .Where(this.abstractClassNames.Contains)
                .Select(className => $"{className}TypeRepository.cs")
                .Append(RepositoryProviderFileName)
                .OrderBy(fileName => fileName, StringComparer.Ordinal)
                .ToArray();

            var goldenFileNames = GeneratedOutput.QueryRelativeFileNames(this.expectedDirectory);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(goldenFileNames, Is.EqualTo(expectedFileNames), "The repository golden set must contain exactly the representative abstract classes and the repository provider.");

                foreach (var fileName in expectedFileNames.Intersect(goldenFileNames, StringComparer.Ordinal))
                {
                    var stagedSource = await GeneratorSetupFixture.ReadSourceAsync(Path.Combine(this.stagingDirectory.FullName, fileName));
                    var goldenSource = await GeneratorSetupFixture.ReadSourceAsync(Path.Combine(this.expectedDirectory.FullName, fileName));

                    Assert.That(stagedSource, Is.EqualTo(goldenSource), $"Generated repository file '{fileName}' differs from its reviewed golden.");
                }
            }
        }

        [Test]
        public async Task VerifyThatGenerationFailsForAClassWithoutAConcreteClassInItsSubtree()
        {
            var model = GeneratorSetupFixture.ReadFunctionalData();

            var classes = GeneratorSetupFixture.QueryFunctionalDataPackage(model).QueryPackages()
                .SelectMany(package => package.PackagedElement.OfType<IClass>())
                .ToArray();

            var leafClass = classes
                .Where(umlClass => !umlClass.IsAbstract && umlClass.QueryConcreteSubtreeClasses(classes).Count == 1)
                .OrderBy(umlClass => umlClass.Name, StringComparer.Ordinal)
                .First();

            leafClass.IsAbstract = true;

            var outputDirectory = new DirectoryInfo(Path.Combine(TestContext.CurrentContext.TestDirectory, "UML", "_EmptySubtreeRepository"));

            if (outputDirectory.Exists)
            {
                outputDirectory.Delete(true);
            }

            using (Assert.EnterMultipleScope())
            {
                await Assert.ThatAsync(() => new UmlRepositoryGenerator().GenerateAsync(model, outputDirectory),
                    Throws.InvalidOperationException.With.Message.Contains($"'{leafClass.Name}'").And.Message.Contains("no concrete class"),
                    $"A repository of '{leafClass.Name}' without a concrete class in its subtree must fail generation.");

                Assert.That(outputDirectory.Exists, Is.False, "A batch with a repository that reads nothing must not be written.");
            }
        }

        [Test]
        public void VerifyThatGenerationRejectsNullArguments()
        {
            var generator = new UmlRepositoryGenerator();
            var model = GeneratorSetupFixture.ReadFunctionalData();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => generator.GenerateAsync((uml4net.xmi.Readers.XmiReaderResult)null!, this.stagingDirectory), Throws.ArgumentNullException);
                Assert.That(() => generator.GenerateAsync(model, null!), Throws.ArgumentNullException);
            }
        }
    }
}
