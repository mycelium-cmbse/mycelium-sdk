// ------------------------------------------------------------------------------------------------
//  <copyright file="OpenApiCarterModuleGeneratorTestFixture.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.CodeGenerator.Tests.Generators.OpenApiHandleBarsGenerators
{
    using Microsoft.OpenApi;

    using Mycelium.SDK.CodeGenerator.Generators.OpenApiHandleBarsGenerators;
    using Mycelium.SDK.CodeGenerator.Tests.OpenApi;

    [TestFixture]
    public class OpenApiCarterModuleGeneratorTestFixture
    {
        private static readonly CarterModuleTarget[] Targets = [CarterModuleTarget.ConcurrentServer, CarterModuleTarget.FunctionalDataServer];

        [OneTimeSetUp]
        public async Task OneTimeSetUp()
        {
            var generator = new OpenApiCarterModuleGenerator();

            foreach (var target in Targets)
            {
                var stagingDirectory = QueryStagingDirectory(target);

                if (stagingDirectory.Exists)
                {
                    stagingDirectory.Delete(true);
                }

                var document = await ReadDocumentAsync(target);

                await generator.GenerateAsync(document, stagingDirectory, target);
            }
        }

        [Test]
        public async Task VerifyThatBatchGenerationWritesNoFilesWhenTheDocumentCannotBeGenerated()
        {
            var outputDirectory = new DirectoryInfo(Path.Combine(TestContext.CurrentContext.TestDirectory, "OpenApi", "_Mycelium.Fabric.InvalidAutoGenModules"));

            if (outputDirectory.Exists)
            {
                outputDirectory.Delete(true);
            }

            // An operation without a tag cannot be assigned to a module. The mutation is applied to the
            // freshly read in-memory document; the resource on disk is never touched.
            var document = await OpenApiLoadingTestFixture.ReadSystemsModelingApiAsync();

            document.Paths["/projects"].Operations[HttpMethod.Get].Tags.Clear();

            var generator = new OpenApiCarterModuleGenerator();

            await Assert.ThatAsync(() => generator.GenerateAsync(document, outputDirectory, CarterModuleTarget.ConcurrentServer), Throws.TypeOf<InvalidOperationException>());

            outputDirectory.Refresh();

            Assert.That(outputDirectory.Exists, Is.False, "Batch preflight failure created the destination directory.");
        }

        [Test]
        public async Task VerifyThatBatchGenerationWritesNoFilesWhenTheTargetIsUndefined()
        {
            var outputDirectory = new DirectoryInfo(Path.Combine(TestContext.CurrentContext.TestDirectory, "OpenApi", "_Mycelium.Fabric.UndefinedTargetAutoGenModules"));

            if (outputDirectory.Exists)
            {
                outputDirectory.Delete(true);
            }

            var document = await OpenApiLoadingTestFixture.ReadFunctionalDataServiceApiAsync();
            var generator = new OpenApiCarterModuleGenerator();

            await Assert.ThatAsync(() => generator.GenerateAsync(document, outputDirectory, (CarterModuleTarget)int.MaxValue),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property(nameof(ArgumentException.ParamName)).EqualTo("target"));

            outputDirectory.Refresh();

            Assert.That(outputDirectory.Exists, Is.False, "An undefined target created the destination directory.");
        }

        [TestCaseSource(nameof(Targets))]
        public async Task VerifyThatGeneratedModulesMatchTheirGoldenFiles(CarterModuleTarget target)
        {
            var stagingDirectory = QueryStagingDirectory(target);
            var expectedDirectory = QueryExpectedDirectory(target);

            var stagedFileNames = GeneratedOutput.QueryRelativeFileNames(stagingDirectory);
            var goldenFileNames = GeneratedOutput.QueryRelativeFileNames(expectedDirectory);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(stagedFileNames, Is.EqualTo(goldenFileNames), "The generated and reviewed module manifests differ.");

                foreach (var fileName in stagedFileNames.Intersect(goldenFileNames, StringComparer.Ordinal))
                {
                    var stagedContent = await File.ReadAllTextAsync(Path.Combine(stagingDirectory.FullName, fileName));
                    var goldenContent = await File.ReadAllTextAsync(Path.Combine(expectedDirectory.FullName, fileName));

                    Assert.That(stagedContent, Is.EqualTo(goldenContent), $"Generated '{fileName}' differs from its approved golden.");
                }
            }
        }

        private static Task<OpenApiDocument> ReadDocumentAsync(CarterModuleTarget target)
        {
            return target switch
            {
                CarterModuleTarget.ConcurrentServer => OpenApiLoadingTestFixture.ReadSystemsModelingApiAsync(),
                CarterModuleTarget.FunctionalDataServer => OpenApiLoadingTestFixture.ReadFunctionalDataServiceApiAsync(),
                _ => throw new ArgumentOutOfRangeException(nameof(target), target, null)
            };
        }

        private static DirectoryInfo QueryStagingDirectory(CarterModuleTarget target)
        {
            var folderName = target switch
            {
                CarterModuleTarget.ConcurrentServer => "_Mycelium.Fabric.AutoGenModules",
                CarterModuleTarget.FunctionalDataServer => "_Mycelium.Fabric.FunctionalDataServer.AutoGenModules",
                _ => throw new ArgumentOutOfRangeException(nameof(target), target, null)
            };

            return new DirectoryInfo(Path.Combine(TestContext.CurrentContext.TestDirectory, "OpenApi", folderName));
        }

        private static DirectoryInfo QueryExpectedDirectory(CarterModuleTarget target)
        {
            var relativePath = target switch
            {
                CarterModuleTarget.ConcurrentServer => Path.Combine("Expected", "OpenApi", "AutoGenModules"),
                CarterModuleTarget.FunctionalDataServer => Path.Combine("Expected", "OpenApi", "FunctionalDataServer", "AutoGenModules"),
                _ => throw new ArgumentOutOfRangeException(nameof(target), target, null)
            };

            return new DirectoryInfo(Path.Combine(TestContext.CurrentContext.TestDirectory, relativePath));
        }
    }
}
