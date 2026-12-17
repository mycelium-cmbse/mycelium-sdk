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
    using System.Text.RegularExpressions;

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

            Assert.That(stagedFileNames, Is.EqualTo(expectedFileNames), "Every abstract class, and no other class of the packaged model, must get exactly one repository, beside the provider.");
        }

        [Test]
        public async Task VerifyThatAConcreteClassWithSubclassesGetsARepositoryOverItselfAndItsSubclasses()
        {
            var concreteParentModel = GeneratorSetupFixture.ReadFunctionalData();

            var message = GeneratorSetupFixture.QueryFunctionalDataPackage(concreteParentModel).QueryPackages()
                .SelectMany(package => package.PackagedElement.OfType<IClass>())
                .Single(umlClass => umlClass.Name == "Message");

            message.IsAbstract = false;

            var ancestorNames = message.QueryAllGeneralClassifiers()
                .Where(general => !ReferenceEquals(general, message))
                .Select(general => general.Name)
                .ToArray();

            var outputDirectory = new DirectoryInfo(Path.Combine(TestContext.CurrentContext.TestDirectory, "UML", "_ConcreteParentRepositories"));

            if (outputDirectory.Exists)
            {
                outputDirectory.Delete(true);
            }

            await new UmlRepositoryGenerator().GenerateAsync(concreteParentModel, outputDirectory);

            var repositorySource = NormalizeWhitespace(await GeneratorSetupFixture.ReadSourceAsync(Path.Combine(outputDirectory.FullName, "MessageTypeRepository.cs")));
            var providerSource = NormalizeWhitespace(await GeneratorSetupFixture.ReadSourceAsync(Path.Combine(outputDirectory.FullName, RepositoryProviderFileName)));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(repositorySource, Does.Contain("public MessageTypeRepository(IDao<IComment> commentDao, IDao<IMessage> messageDao, IDao<IReply> replyDao) : base(commentDao, messageDao, replyDao)"),
                    "The repository of the concrete class 'Message' does not take the DAOs of 'Comment', 'Message' and 'Reply' in ordinal name order.");

                Assert.That(ancestorNames, Is.Not.Empty, "The class 'Message' has no ancestor whose concrete class kinds could be checked.");

                foreach (var classKind in ancestorNames.Prepend(message.Name))
                {
                    var concreteClassKinds = Regex.Match(providerSource, $@"\[""{classKind}""\] = \[(?<kinds>[^\]]*)\]").Groups["kinds"].Value;

                    Assert.That(concreteClassKinds, Does.Contain(@"""Message"","), $"The concrete class kinds of '{classKind}' in the repository provider do not include 'Message'.");
                }
            }
        }

        private static string NormalizeWhitespace(string source)
        {
            return string.Join(" ", source.Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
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
    }
}
