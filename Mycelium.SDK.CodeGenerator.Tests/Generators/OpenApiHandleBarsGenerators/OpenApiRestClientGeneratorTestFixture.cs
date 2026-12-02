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
    using System.Text.Json.Nodes;

    using HandlebarsDotNet;

    using Microsoft.OpenApi;

    using Mycelium.SDK.CodeGenerator.Extensions;
    using Mycelium.SDK.CodeGenerator.Generators.OpenApiHandleBarsGenerators;
    using Mycelium.SDK.CodeGenerator.Tests.OpenApi;

    using NUnit.Framework.Constraints;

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
        public async Task VerifyThatBatchGenerationWritesNoFilesWhenAnOperationHasNoTag()
        {
            var document = await OpenApiLoadingTestFixture.ReadFunctionalDataServiceApiAsync();

            document.Paths["/mycelium/session"].Operations[HttpMethod.Get].Tags.Clear();

            await AssertGenerationFailsWithoutOutputAsync(document, Throws.InstanceOf<InvalidOperationException>());
        }

        [Test]
        public async Task VerifyThatBatchGenerationWritesNoFilesWhenAResponseHasNoReviewedMapping()
        {
            var document = await OpenApiLoadingTestFixture.ReadFunctionalDataServiceApiAsync();

            document.AddComponent("Workspace", new OpenApiSchema { Type = JsonSchemaType.Object });

            document.Paths["/mycelium/session"].Operations[HttpMethod.Get].Responses["200"].Content["application/json"] = new OpenApiMediaType { Schema = new OpenApiSchemaReference("Workspace", document) };

            await AssertGenerationFailsWithoutOutputAsync(document, Throws.InstanceOf<HandlebarsException>().With.InnerException.Message.Contains("no mapping for 'Workspace'"));
        }

        [Test]
        public async Task VerifyThatBatchGenerationWritesNoFilesWhenAResponseIsNotReadable()
        {
            var document = await OpenApiLoadingTestFixture.ReadFunctionalDataServiceApiAsync();

            document.Paths["/mycelium/session"].Operations[HttpMethod.Get].Responses["200"].Content["application/json"] = new OpenApiMediaType { Schema = new OpenApiSchemaReference("User", document) };

            await AssertGenerationFailsWithoutOutputAsync(document, Throws.InstanceOf<HandlebarsException>().With.InnerException.InstanceOf<InvalidOperationException>());
        }

        [Test]
        public async Task VerifyThatBatchGenerationWritesNoFilesWhenAnOperationDeclaresTwoSuccessResponses()
        {
            var document = await OpenApiLoadingTestFixture.ReadFunctionalDataServiceApiAsync();
            var responses = document.Paths["/mycelium/users/{userId}"].Operations[HttpMethod.Delete].Responses;

            responses["200"] = responses["204"];

            await AssertGenerationFailsWithoutOutputAsync(document, Throws.InstanceOf<HandlebarsException>().With.InnerException.InstanceOf<InvalidOperationException>());
        }

        [Test]
        public async Task VerifyThatBatchGenerationWritesNoFilesWhenAParameterIsInAHeader()
        {
            var document = await OpenApiLoadingTestFixture.ReadFunctionalDataServiceApiAsync();

            document.Paths["/mycelium/session"].Operations[HttpMethod.Get].Parameters = [new OpenApiParameter { Name = "X-Trace", In = ParameterLocation.Header, Schema = new OpenApiSchema { Type = JsonSchemaType.String } }];

            await AssertGenerationFailsWithoutOutputAsync(document, Throws.InstanceOf<HandlebarsException>().With.InnerException.InstanceOf<InvalidOperationException>());
        }

        [Test]
        public async Task VerifyThatBatchGenerationWritesNoFilesWhenAParameterHasNoCSharpType()
        {
            var document = await OpenApiLoadingTestFixture.ReadFunctionalDataServiceApiAsync();

            document.Paths["/mycelium/session"].Operations[HttpMethod.Get].Parameters = [new OpenApiParameter { Name = "filter", In = ParameterLocation.Query, Schema = new OpenApiSchema { Type = JsonSchemaType.String } }];

            await AssertGenerationFailsWithoutOutputAsync(document, Throws.InstanceOf<HandlebarsException>().With.InnerException.InstanceOf<InvalidOperationException>());
        }

        [Test]
        public async Task VerifyThatBatchGenerationWritesNoFilesWhenARequestBodyIsOptional()
        {
            var document = await OpenApiLoadingTestFixture.ReadFunctionalDataServiceApiAsync();

            ((OpenApiRequestBody)document.Paths["/mycelium/organizations"].Operations[HttpMethod.Post].RequestBody).Required = false;

            await AssertGenerationFailsWithoutOutputAsync(document, Throws.InstanceOf<HandlebarsException>().With.InnerException.InstanceOf<InvalidOperationException>());
        }

        [Test]
        public async Task VerifyThatBatchGenerationWritesNoFilesWhenARequestBodyIsNotADataTransferObject()
        {
            var document = await OpenApiLoadingTestFixture.ReadFunctionalDataServiceApiAsync();

            document.Paths["/mycelium/organizations/{organizationId}"].Operations[HttpMethod.Patch].RequestBody.Content["application/json"] = new OpenApiMediaType { Schema = new OpenApiSchemaReference("Session", document) };

            await AssertGenerationFailsWithoutOutputAsync(document, Throws.InstanceOf<HandlebarsException>().With.InnerException.InstanceOf<InvalidOperationException>());
        }

        [Test]
        public async Task VerifyThatBatchGenerationWritesNoFilesWhenARequestBodyIsNotJson()
        {
            var document = await OpenApiLoadingTestFixture.ReadFunctionalDataServiceApiAsync();
            var content = document.Paths["/mycelium/organizations"].Operations[HttpMethod.Post].RequestBody.Content;

            content.Clear();
            content["text/plain"] = new OpenApiMediaType { Schema = new OpenApiSchema { Type = JsonSchemaType.String } };

            await AssertGenerationFailsWithoutOutputAsync(document, Throws.InstanceOf<HandlebarsException>().With.InnerException.InstanceOf<InvalidOperationException>());
        }

        [Test]
        public async Task VerifyThatBatchGenerationWritesNoFilesWhenAQueryFlagIsRequired()
        {
            var document = await OpenApiLoadingTestFixture.ReadFunctionalDataServiceApiAsync();

            document.Paths["/mycelium/session"].Operations[HttpMethod.Get].Parameters = [new OpenApiParameter { Name = "watch", In = ParameterLocation.Query, Required = true, Schema = new OpenApiSchema { Type = JsonSchemaType.Boolean } }];

            await AssertGenerationFailsWithoutOutputAsync(document, Throws.InstanceOf<HandlebarsException>().With.InnerException.InstanceOf<InvalidOperationException>());
        }

        [Test]
        public async Task VerifyThatBatchGenerationWritesNoFilesWhenAQueryFlagDefaultIsNotABoolean()
        {
            var document = await OpenApiLoadingTestFixture.ReadFunctionalDataServiceApiAsync();

            document.Paths["/mycelium/session"].Operations[HttpMethod.Get].Parameters = [new OpenApiParameter { Name = "watch", In = ParameterLocation.Query, Schema = new OpenApiSchema { Type = JsonSchemaType.Boolean, Default = JsonValue.Create("yes") } }];

            await AssertGenerationFailsWithoutOutputAsync(document, Throws.InstanceOf<HandlebarsException>().With.InnerException.InstanceOf<InvalidOperationException>());
        }

        [Test]
        public async Task VerifyThatSingleClientGenerationMatchesItsGolden()
        {
            var document = await OpenApiLoadingTestFixture.ReadFunctionalDataServiceApiAsync();
            var operations = document.QueryClientOperationGroups().Single(group => group.Key == "Session");

            var source = await new OpenApiRestClientGenerator().GenerateClientAsync(CreateSingleArtifactDirectory(), operations);

            Assert.That(source, Is.EqualTo(await File.ReadAllTextAsync(Path.Combine(this.expectedDirectory.FullName, "SessionApi.cs"))));
        }

        [Test]
        public async Task VerifyThatSingleInterfaceGenerationMatchesItsGolden()
        {
            var document = await OpenApiLoadingTestFixture.ReadFunctionalDataServiceApiAsync();

            var source = await new OpenApiRestClientGenerator().GenerateInterfaceAsync(CreateSingleArtifactDirectory(), document.QueryClientOperationGroups());

            Assert.That(source, Is.EqualTo(await File.ReadAllTextAsync(Path.Combine(this.expectedDirectory.FullName, "IFunctionalDataServiceClient.cs"))));
        }

        [Test]
        public async Task VerifyThatAQueryFlagDefaultingToTrueIsGeneratedWithThatDefault()
        {
            var document = await OpenApiLoadingTestFixture.ReadFunctionalDataServiceApiAsync();

            document.Paths["/mycelium/session"].Operations[HttpMethod.Get].Parameters = [new OpenApiParameter { Name = "watch", In = ParameterLocation.Query, Schema = new OpenApiSchema { Type = JsonSchemaType.Boolean, Default = JsonValue.Create(true) } }];

            var operations = document.QueryClientOperationGroups().Single(group => group.Key == "Session");
            var source = await new OpenApiRestClientGenerator().GenerateClientAsync(CreateSingleArtifactDirectory(), operations);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(source, Does.Contain("GetSessionAsync(bool watch = true, CancellationToken cancellationToken = default)"));
                Assert.That(source, Does.Contain("query.Add(\"watch\", watch);"));
            }
        }

        [Test]
        public async Task VerifyThatAnOperationTheExportLeavesUndocumentedIsDocumentedByFallbacks()
        {
            var document = await OpenApiLoadingTestFixture.ReadFunctionalDataServiceApiAsync();
            var operation = document.Paths["/mycelium/session"].Operations[HttpMethod.Get];

            operation.Summary = null;
            ((OpenApiResponse)operation.Responses["200"]).Description = null;
            operation.Responses["4XX"] = operation.Responses["default"];

            var source = await new OpenApiRestClientGenerator().GenerateInterfaceAsync(CreateSingleArtifactDirectory(), document.QueryClientOperationGroups());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(source, Does.Contain("/// GetSessionAsync."), "The method name does not stand in for a missing summary.");
                Assert.That(source, Does.Contain("/// The response."), "No sentence stands in for a missing response description.");
                Assert.That(source, Does.Contain("not a success, such as 4XX."), "A status code range is not written as declared.");
            }
        }

        [Test]
        public async Task VerifyThatInternalOperationsAreLeftOutOfTheClient()
        {
            var document = await OpenApiLoadingTestFixture.ReadFunctionalDataServiceApiAsync();

            var clientOperationIds = document.QueryClientOperationGroups()
                .SelectMany(group => group)
                .Select(searchResult => searchResult.Operation.OperationId)
                .ToArray();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(clientOperationIds, Does.Not.Contain("checkAccess"), "The internal access check reached the client.");
                Assert.That(clientOperationIds, Has.Length.EqualTo(document.QueryOperationGroups().Sum(group => group.Count()) - 1), "Only the internal access check should be left out.");
            }
        }

        [Test]
        public void VerifyThatGenerationRejectsNullArguments()
        {
            var generator = new OpenApiRestClientGenerator();
            var outputDirectory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => generator.GenerateAsync(null, outputDirectory), Throws.ArgumentNullException);
                Assert.That(() => generator.GenerateAsync(new OpenApiDocument(), null), Throws.ArgumentNullException);
                Assert.That(() => generator.GenerateClientAsync(null, null), Throws.ArgumentNullException);
                Assert.That(() => generator.GenerateClientAsync(outputDirectory, null), Throws.ArgumentNullException);
                Assert.That(() => generator.GenerateInterfaceAsync(null, []), Throws.ArgumentNullException);
                Assert.That(() => generator.GenerateInterfaceAsync(outputDirectory, null), Throws.ArgumentNullException);
            }
        }

        private static DirectoryInfo CreateSingleArtifactDirectory()
        {
            var directory = new DirectoryInfo(Path.Combine(TestContext.CurrentContext.TestDirectory, "OpenApi", "_Mycelium.SDK.REST.SingleAutoGenRestClient", TestContext.CurrentContext.Test.Name));

            if (directory.Exists)
            {
                directory.Delete(true);
            }

            directory.Create();

            return directory;
        }

        private static async Task AssertGenerationFailsWithoutOutputAsync(OpenApiDocument document, IResolveConstraint constraint)
        {
            // The mutation is applied to the freshly read in-memory document; the resource is never touched.
            var outputDirectory = new DirectoryInfo(Path.Combine(TestContext.CurrentContext.TestDirectory, "OpenApi", "_Mycelium.SDK.REST.InvalidAutoGenRestClient"));

            if (outputDirectory.Exists)
            {
                outputDirectory.Delete(true);
            }

            var generator = new OpenApiRestClientGenerator();

            await Assert.ThatAsync(() => generator.GenerateAsync(document, outputDirectory), constraint);

            outputDirectory.Refresh();

            Assert.That(outputDirectory.Exists, Is.False, "Batch preflight failure created the destination directory.");
        }
    }
}
