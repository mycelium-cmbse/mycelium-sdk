// ------------------------------------------------------------------------------------------------
//  <copyright file="UmlServiceGeneratorTestFixture.cs" company="Starion Group S.A.">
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

    using uml4net.Classification;
    using uml4net.Extensions;
    using uml4net.StructuredClassifiers;
    using uml4net.xmi.Readers;

    [TestFixture]
    public class UmlServiceGeneratorTestFixture
    {
        private const string ServiceProviderFileName = "ThingServiceProvider.cs";

        private const string ServiceRegistrationFileName = "ThingServiceCollectionExtensions.cs";

        private HashSet<string> classNames;

        private DirectoryInfo expectedDirectory;

        private DirectoryInfo stagingDirectory;

        [OneTimeSetUp]
        public async Task OneTimeSetUp()
        {
            this.expectedDirectory = new DirectoryInfo(Path.Combine(TestContext.CurrentContext.TestDirectory, "Expected", "UML", "AutoGenServices"));

            this.stagingDirectory = new DirectoryInfo(Path.Combine(TestContext.CurrentContext.TestDirectory, "UML", "_Mycelium.Fabric.AutoGenServices"));

            if (this.stagingDirectory.Exists)
            {
                this.stagingDirectory.Delete(true);
            }

            var xmiReaderResult = GeneratorSetupFixture.ReadFunctionalData();

            this.classNames = GeneratorSetupFixture.QueryFunctionalDataPackage(xmiReaderResult).QueryPackages()
                .SelectMany(package => package.PackagedElement.OfType<IClass>())
                .Select(umlClass => umlClass.Name)
                .ToHashSet(StringComparer.Ordinal);

            await new UmlServiceInterfaceGenerator().GenerateAsync(xmiReaderResult, this.stagingDirectory);

            await new UmlServiceGenerator().GenerateAsync(xmiReaderResult, this.stagingDirectory);
        }

        [Test]
        [Category("Expected")]
        public async Task VerifyThatRepresentativeServicesMatchTheirGoldens()
        {
            Assert.That(this.expectedDirectory.Exists, Is.True, "The representative service golden directory Expected/UML/AutoGenServices is missing.");

            if (!this.expectedDirectory.Exists)
            {
                return;
            }

            var expectedFileNames = new RepresentativeClasses()
                .Where(this.classNames.Contains)
                .Select(className => $"{className}Service.cs")
                .Append(ServiceProviderFileName)
                .Append(ServiceRegistrationFileName)
                .OrderBy(fileName => fileName, StringComparer.Ordinal)
                .ToArray();

            var goldenFileNames = GeneratedOutput.QueryRelativeFileNames(this.expectedDirectory)
                .Where(this.IsServiceFileName)
                .ToArray();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(goldenFileNames, Is.EqualTo(expectedFileNames), "The service golden set must contain exactly the representative classes, the service provider and the service registration.");

                foreach (var fileName in expectedFileNames.Intersect(goldenFileNames, StringComparer.Ordinal))
                {
                    var stagedSource = await GeneratorSetupFixture.ReadSourceAsync(Path.Combine(this.stagingDirectory.FullName, fileName));
                    var goldenSource = await GeneratorSetupFixture.ReadSourceAsync(Path.Combine(this.expectedDirectory.FullName, fileName));

                    Assert.That(stagedSource, Is.EqualTo(goldenSource), $"Generated service file '{fileName}' differs from its reviewed golden.");
                }
            }
        }

        [Test]
        public async Task VerifyThatGenerationFailsForARequiredPartOfAbstractType()
        {
            var abstractModel = GeneratorSetupFixture.ReadFunctionalData();

            var (owner, partProperty) = QueryFirstRequiredPart(abstractModel);

            ((IClass)partProperty.Type).IsAbstract = true;

            var outputDirectory = new DirectoryInfo(Path.Combine(TestContext.CurrentContext.TestDirectory, "UML", "_AbstractPartService"));

            if (outputDirectory.Exists)
            {
                outputDirectory.Delete(true);
            }

            using (Assert.EnterMultipleScope())
            {
                await Assert.ThatAsync(() => new UmlServiceGenerator().GenerateAsync(abstractModel, outputDirectory),
                    Throws.InvalidOperationException.With.Message.Contains(partProperty.Describe()).And.Message.Contains("abstract"),
                    $"A required part of abstract type in '{owner.Name}' must fail generation.");

                Assert.That(outputDirectory.Exists, Is.False, "A batch with a required part of abstract type must not be written.");
            }
        }

        private static (IClass Owner, IProperty PartProperty) QueryFirstRequiredPart(XmiReaderResult model)
        {
            return GeneratorSetupFixture.QueryFunctionalDataPackage(model).QueryPackages()
                .SelectMany(package => package.PackagedElement.OfType<IClass>())
                .Where(umlClass => !umlClass.IsAbstract)
                .OrderBy(umlClass => umlClass.Name, StringComparer.Ordinal)
                .SelectMany(umlClass => umlClass.QueryRequiredPartProperties().Select(property => (Owner: umlClass, PartProperty: property)))
                .First();
        }

        private bool IsServiceFileName(string fileName)
        {
            return string.Equals(fileName, ServiceProviderFileName, StringComparison.Ordinal) ||
                string.Equals(fileName, ServiceRegistrationFileName, StringComparison.Ordinal) ||
                (fileName.EndsWith("Service.cs", StringComparison.Ordinal) && this.classNames.Contains(fileName[..^"Service.cs".Length]));
        }
    }
}
