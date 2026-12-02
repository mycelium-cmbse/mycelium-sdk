// ------------------------------------------------------------------------------------------------
//  <copyright file="OpenApiOperationExtensionsTestFixture.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.CodeGenerator.Tests.Extensions
{
    using Microsoft.OpenApi;

    using Mycelium.SDK.CodeGenerator.Extensions;
    using Mycelium.SDK.CodeGenerator.Tests.OpenApi;

    /// <summary>
    /// Covers the guards of the client queries that the templates never reach, because each template asks
    /// a narrower question first.
    /// </summary>
    [TestFixture]
    public class OpenApiOperationExtensionsTestFixture
    {
        [Test]
        public async Task VerifyThatTheResponseTypeOfAnOperationNotAnsweringWithDataTransferObjectsIsRefused()
        {
            var document = await OpenApiLoadingTestFixture.ReadFunctionalDataServiceApiAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => QueryOperation(document, "getSession").QueryResponseTypeName(), Throws.InvalidOperationException);
                Assert.That(() => QueryOperation(document, "deleteUser").QueryResponseTypeName(), Throws.InvalidOperationException);
            }
        }

        [Test]
        public async Task VerifyThatTheNameOfARequestBodyNotTypedByDataTransferObjectsIsRefused()
        {
            var document = await OpenApiLoadingTestFixture.ReadFunctionalDataServiceApiAsync();

            document.Paths["/mycelium/organizations/{organizationId}"].Operations[HttpMethod.Patch].RequestBody.Content["application/json"] = new OpenApiMediaType { Schema = new OpenApiSchemaReference("Session", document) };

            Assert.That(() => QueryOperation(document, "updateOrganization").QueryRequestBodyName(), Throws.InvalidOperationException.With.Message.Contains("not typed by data transfer objects"));
        }

        [Test]
        public async Task VerifyThatTheRequestBodyOfAnOperationWithoutOneIsRefused()
        {
            var document = await OpenApiLoadingTestFixture.ReadFunctionalDataServiceApiAsync();

            Assert.That(() => QueryOperation(document, "getSession").QueryRequestBodyIsCollection(), Throws.InvalidOperationException.With.Message.Contains("has no request body"));
        }

        private static SearchResult QueryOperation(OpenApiDocument document, string operationId)
        {
            return document.QueryClientOperationGroups()
                .SelectMany(group => group)
                .Single(searchResult => searchResult.Operation.OperationId == operationId);
        }
    }
}
