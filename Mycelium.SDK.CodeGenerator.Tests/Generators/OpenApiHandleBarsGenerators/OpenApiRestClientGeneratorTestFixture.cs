// ------------------------------------------------------------------------------------------------
//  <copyright file="OpenApiRestClientGeneratorTestFixture.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.CodeGenerator.Tests.Generators.OpenApiHandleBarsGenerators
{
    using HandlebarsDotNet;

    using Microsoft.OpenApi;

    using Mycelium.SDK.CodeGenerator.Generators.OpenApiHandleBarsGenerators;
    using Mycelium.SDK.CodeGenerator.Tests.OpenApi;

    [TestFixture]
    public class OpenApiRestClientGeneratorTestFixture
    {
        private DirectoryInfo committedDirectory;
        private DirectoryInfo expectedDirectory;
        private DirectoryInfo stagingDirectory;

        [OneTimeSetUp]
        public async Task OneTimeSetUp()
        {
            this.committedDirectory = new DirectoryInfo(Path.Combine(TestContext.CurrentContext.TestDirectory, "Committed", "Mycelium.SDK.REST", "AutoGenRestClient"));

            this.expectedDirectory = new DirectoryInfo(Path.Combine(TestContext.CurrentContext.TestDirectory, "Expected", "OpenApi", "AutoGenRestClient"));

            this.stagingDirectory = new DirectoryInfo(Path.Combine(TestContext.CurrentContext.TestDirectory, "OpenApi", "_Mycelium.SDK.REST.AutoGenRestClient"));

            if (this.stagingDirectory.Exists)
            {
                this.stagingDirectory.Delete(true);
            }

            var document = await OpenApiLoadingTestFixture.ReadFunctionalDataServiceApiAsync();
            var generator = new OpenApiRestClientGenerator();

            await generator.GenerateAsync(document, this.stagingDirectory);
        }

        [Test]
        [Category("Expected")]
        public async Task VerifyThatGeneratedClientMatchesItsGoldenFiles()
        {
            var stagedFileNames = GeneratedOutput.QueryRelativeFileNames(this.stagingDirectory);
            var goldenFileNames = GeneratedOutput.QueryRelativeFileNames(this.expectedDirectory);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(stagedFileNames, Is.EqualTo(goldenFileNames), "The generated and reviewed client manifests differ.");

                foreach (var fileName in stagedFileNames.Intersect(goldenFileNames, StringComparer.Ordinal))
                {
                    var stagedContent = await File.ReadAllTextAsync(Path.Combine(this.stagingDirectory.FullName, fileName));
                    var goldenContent = await File.ReadAllTextAsync(Path.Combine(this.expectedDirectory.FullName, fileName));

                    Assert.That(stagedContent, Is.EqualTo(goldenContent), $"Generated '{fileName}' differs from its approved golden.");
                }
            }
        }

        [Test]
        public async Task VerifyThatGeneratedClientMatchesTheCommittedSource()
        {
            Assert.That(this.committedDirectory.Exists, Is.True, "The committed REST client directory was not copied to the test output.");

            var stagedFileNames = GeneratedOutput.QueryRelativeFileNames(this.stagingDirectory);
            var committedFileNames = GeneratedOutput.QueryRelativeFileNames(this.committedDirectory);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(stagedFileNames, Is.EqualTo(committedFileNames), "The staged and committed client manifests differ.");

                foreach (var fileName in stagedFileNames.Intersect(committedFileNames, StringComparer.Ordinal))
                {
                    var stagedContent = await File.ReadAllTextAsync(Path.Combine(this.stagingDirectory.FullName, fileName));
                    var committedContent = await File.ReadAllTextAsync(Path.Combine(this.committedDirectory.FullName, fileName));

                    Assert.That(stagedContent, Is.EqualTo(committedContent), $"Generated '{fileName}' differs from the committed source.");
                }
            }
        }

        [Test]
        public async Task VerifyThatBatchGenerationWritesNoFilesWhenAResponseHasNoReviewedMapping()
        {
            // The mutation is applied to the freshly read in-memory document; the resource is never touched.
            var document = await OpenApiLoadingTestFixture.ReadFunctionalDataServiceApiAsync();

            document.AddComponent("Workspace", new OpenApiSchema { Type = JsonSchemaType.Object });

            document.Paths["/mycelium/session"].Operations[HttpMethod.Get].Responses["200"].Content["application/json"] = new OpenApiMediaType { Schema = new OpenApiSchemaReference("Workspace", document) };

            var outputDirectory = new DirectoryInfo(Path.Combine(TestContext.CurrentContext.TestDirectory, "OpenApi", "_Mycelium.SDK.REST.InvalidAutoGenRestClient"));

            if (outputDirectory.Exists)
            {
                outputDirectory.Delete(true);
            }

            var generator = new OpenApiRestClientGenerator();

            await Assert.ThatAsync(() => generator.GenerateAsync(document, outputDirectory), Throws.InstanceOf<HandlebarsException>().With.InnerException.InnerException.Message.Contains("no mapping for 'Workspace'"));

            outputDirectory.Refresh();

            Assert.That(outputDirectory.Exists, Is.False, "Batch preflight failure created the destination directory.");
        }
    }
}
