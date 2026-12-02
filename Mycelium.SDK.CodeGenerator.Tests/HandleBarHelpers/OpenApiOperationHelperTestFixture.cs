// ------------------------------------------------------------------------------------------------
//  <copyright file="OpenApiOperationHelperTestFixture.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.CodeGenerator.Tests.HandleBarHelpers
{
    using HandlebarsDotNet;
    using HandlebarsDotNet.Helpers;

    using Microsoft.OpenApi;

    using Mycelium.SDK.CodeGenerator.Extensions;
    using Mycelium.SDK.CodeGenerator.HandleBarHelpers;
    using Mycelium.SDK.CodeGenerator.Tests.OpenApi;

    /// <summary>
    /// Covers the argument checks of the reviewed response table, which a well-formed template never trips.
    /// </summary>
    [TestFixture]
    public class OpenApiOperationHelperTestFixture
    {
        private IHandlebars handlebars;

        private SearchResult getSession;

        [SetUp]
        public async Task SetUp()
        {
            this.handlebars = Handlebars.CreateSharedEnvironment();
            HandlebarsHelpers.Register(this.handlebars);
            this.handlebars.RegisterOpenApiOperationHelper();

            var document = await OpenApiLoadingTestFixture.ReadFunctionalDataServiceApiAsync();

            this.getSession = document.QueryClientOperationGroups()
                .SelectMany(group => group)
                .Single(searchResult => searchResult.Operation.OperationId == "getSession");
        }

        [Test]
        public void VerifyThatTheResponseTableMapsTheSchemaOfTheResponse()
        {
            var template = this.handlebars.Compile("{{ Operation.WriteMappedResponseTypeName this \"Other\" \"OtherType\" \"Session\" \"SessionType\" }}");

            Assert.That(template(this.getSession), Is.EqualTo("SessionType"));
        }

        [TestCase("{{ Operation.WriteMappedResponseTypeName this \"Session\" }}")]
        [TestCase("{{ Operation.WriteMappedResponseTypeName this \"Session\" \"SessionType\" \"Other\" }}")]
        [TestCase("{{ Operation.WriteMappedResponseTypeName \"Session\" \"Session\" \"SessionType\" }}")]
        public void VerifyThatTheResponseTableRequiresAnOperationFollowedByKeyValuePairs(string source)
        {
            var template = this.handlebars.Compile(source);

            Assert.That(() => template(this.getSession), Throws.InstanceOf<HandlebarsException>().With.Message.Contains("requires an operation followed by at least one key/value pair"));
        }

        [Test]
        public void VerifyThatTheResponseTableRequiresStringKeysAndValues()
        {
            var template = this.handlebars.Compile("{{ Operation.WriteMappedResponseTypeName this 1 \"SessionType\" }}");

            Assert.That(() => template(this.getSession), Throws.InstanceOf<HandlebarsException>().With.Message.Contains("requires string key/value pairs"));
        }

        [Test]
        public void VerifyThatRegisteringRejectsANullEnvironment()
        {
            IHandlebars nullHandlebars = null;

            Assert.That(() => nullHandlebars.RegisterOpenApiOperationHelper(), Throws.ArgumentNullException);
        }
    }
}
