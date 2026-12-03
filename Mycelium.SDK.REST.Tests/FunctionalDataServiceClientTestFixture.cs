// ------------------------------------------------------------------------------------------------
//  <copyright file="FunctionalDataServiceClientTestFixture.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.REST.Tests
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Reflection;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;

    using Mycelium.SDK.DTO;
    using Mycelium.SDK.REST.Exceptions;
    using Mycelium.SDK.Serializer.Json;

    using RichardSzalay.MockHttp;

    [TestFixture]
    public class FunctionalDataServiceClientTestFixture
    {
        private const string JsonMediaType = "application/json";

        private const string ServerAddress = "http://localhost/fabric/";

        private const string OrganizationsUri = ServerAddress + "mycelium/organizations";

        private static readonly Guid OrganizationId = Guid.Parse("4b1d2c3a-0b4e-4c1a-9a51-6d2e8f0a1c01");

        private static readonly Guid OtherOrganizationId = Guid.Parse("4b1d2c3a-0b4e-4c1a-9a51-6d2e8f0a1c02");

        private static readonly Guid ProjectId = Guid.Parse("4b1d2c3a-0b4e-4c1a-9a51-6d2e8f0a1c03");

        private static readonly Guid UserId = Guid.Parse("4b1d2c3a-0b4e-4c1a-9a51-6d2e8f0a1c04");

        private static readonly object[] IncludeFlags =
        [
            new object[] { false, false, string.Empty },
            new object[] { true, false, "includeReferenced=true" },
            new object[] { false, true, "includeComposed=true" },
            new object[] { true, true, "includeReferenced=true&includeComposed=true" }
        ];

        private static readonly HttpStatusCode[] ErrorStatusCodes = [HttpStatusCode.NotFound, HttpStatusCode.Conflict, HttpStatusCode.InternalServerError];

        private static readonly string[] BodiesThatAreNotAnError = [string.Empty, "{}", "not json", "[]", """{"@type":"Other","description":"Resource not found"}""", """{"@type":"Error"}"""];

        private MockHttpMessageHandler server;

        private Serializer serializer;

        private FunctionalDataServiceClient client;

        [SetUp]
        public void SetUp()
        {
            this.server = new MockHttpMessageHandler();
            this.serializer = new Serializer();

            var httpClient = this.server.ToHttpClient();
            httpClient.BaseAddress = new Uri(ServerAddress);

            this.client = new FunctionalDataServiceClient(httpClient, new DeSerializer(), this.serializer);
        }

        [TearDown]
        public void TearDown()
        {
            this.server.Dispose();
        }

        [Test]
        public async Task VerifyThatAReadReturnsTheDataTransferObjectsInTheOrderTheServerSentThem()
        {
            this.server.Expect(HttpMethod.Get, OrganizationsUri)
                .WithExactQueryString(string.Empty)
                .WithHeaders("Accept", JsonMediaType)
                .Respond(JsonMediaType, this.Serialize([CreateOrganization(OrganizationId), CreateOrganization(OtherOrganizationId)]));

            var organizations = await this.client.GetOrganizationsAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(organizations.Select(organization => organization.Id), Is.EqualTo(new[] { OrganizationId, OtherOrganizationId }), "The organizations are not the ones the server sent, in its order.");
                Assert.That(organizations, Is.All.InstanceOf<Organization>());
                this.server.VerifyNoOutstandingExpectation();
            }
        }

        [TestCaseSource(nameof(IncludeFlags))]
        public async Task VerifyThatOnlyTheSetIncludeFlagsAreSent(bool includeReferenced, bool includeComposed, string expectedQuery)
        {
            this.server.Expect(HttpMethod.Get, $"{OrganizationsUri}/{OrganizationId}")
                .WithExactQueryString(expectedQuery)
                .Respond(JsonMediaType, this.Serialize([CreateOrganization(OrganizationId)]));

            var organization = await this.client.GetOrganizationAsync(OrganizationId, includeReferenced, includeComposed);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(organization.Single().Id, Is.EqualTo(OrganizationId));
                this.server.VerifyNoOutstandingExpectation();
            }
        }

        [Test]
        public async Task VerifyThatACreationSendsItsDataTransferObjectsAsAJsonArray()
        {
            IReadOnlyList<IThing> things = [CreateOrganization(OrganizationId), CreateUser()];

            this.server.Expect(HttpMethod.Post, OrganizationsUri)
                .WithExactQueryString(string.Empty)
                .WithHeaders("Content-Type", JsonMediaType)
                .WithContent(this.Serialize(things))
                .Respond(HttpStatusCode.Created, JsonMediaType, this.Serialize(things));

            var created = await this.client.CreateOrganizationAsync(things);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(created.Select(thing => thing.Id), Is.EqualTo(things.Select(thing => thing.Id)), "The created things are not the ones the server sent.");
                this.server.VerifyNoOutstandingExpectation();
            }
        }

        [Test]
        public async Task VerifyThatAnUpdateSendsTheCompleteDataTransferObject()
        {
            var organization = CreateOrganization(OrganizationId);

            this.server.Expect(HttpMethod.Patch, $"{OrganizationsUri}/{OrganizationId}")
                .WithContent(this.Serialize(organization))
                .Respond(JsonMediaType, this.Serialize([organization]));

            var updated = await this.client.UpdateOrganizationAsync(OrganizationId, organization);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(updated.Single().Id, Is.EqualTo(OrganizationId));
                this.server.VerifyNoOutstandingExpectation();
            }
        }

        [Test]
        public async Task VerifyThatAReplacementSendsTheCompleteSet()
        {
            IReadOnlyList<BranchProtectionRule> rules = [new BranchProtectionRule { Id = Guid.NewGuid(), Name = "main" }, new BranchProtectionRule { Id = Guid.NewGuid(), Name = "release" }];

            this.server.Expect(HttpMethod.Put, $"{ServerAddress}mycelium/projects/{ProjectId}/branch-protection-rules")
                .WithContent(this.Serialize(rules))
                .Respond(JsonMediaType, this.Serialize(rules));

            var replaced = await this.client.ReplaceBranchProtectionRulesAsync(ProjectId, rules);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(replaced.Select(rule => rule.Id), Is.EqualTo(rules.Select(rule => rule.Id)), "The rules are not the ones the server sent.");
                this.server.VerifyNoOutstandingExpectation();
            }
        }

        [Test]
        public async Task VerifyThatADeletionCompletesWhenTheServerAnswersWithNoContent()
        {
            this.server.Expect(HttpMethod.Delete, $"{OrganizationsUri}/{OrganizationId}")
                .Respond(HttpStatusCode.NoContent);

            await this.client.DeleteOrganizationAsync(OrganizationId);

            this.server.VerifyNoOutstandingExpectation();
        }

        [Test]
        public async Task VerifyThatTheSessionIsRead()
        {
            this.server.Expect(HttpMethod.Get, $"{ServerAddress}mycelium/session")
                .Respond(JsonMediaType, $$"""{"Account":{{this.Serialize(CreateUser())}},"PushAvailable":true}""");

            var session = await this.client.GetSessionAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(session.Account.Id, Is.EqualTo(UserId));
                Assert.That(session.PushAvailable, Is.True);
                this.server.VerifyNoOutstandingExpectation();
            }
        }

        [Test]
        public async Task VerifyThatASessionThatIsNotAnAccountAndAFlagThrows([Values("[]", "{}", """{"Account":{},"PushAvailable":true}""", """{"PushAvailable":true}""", """{"Account":null,"PushAvailable":true}""")] string body)
        {
            this.server.When(HttpMethod.Get, $"{ServerAddress}mycelium/session").Respond(JsonMediaType, body);

            await Assert.ThatAsync(() => this.client.GetSessionAsync(), Throws.InstanceOf<JsonException>());
        }

        [Test]
        public async Task VerifyThatASessionWhoseFlagIsNotABooleanThrows()
        {
            this.server.When(HttpMethod.Get, $"{ServerAddress}mycelium/session")
                .Respond(JsonMediaType, $$"""{"Account":{{this.Serialize(CreateUser())}},"PushAvailable":"yes"}""");

            await Assert.ThatAsync(() => this.client.GetSessionAsync(), Throws.InstanceOf<JsonException>());
        }

        [Test]
        public async Task VerifyThatASessionWhoseAccountIsNotAUserThrows()
        {
            this.server.When(HttpMethod.Get, $"{ServerAddress}mycelium/session")
                .Respond(JsonMediaType, $$"""{"Account":{{this.Serialize(CreateOrganization(OrganizationId))}},"PushAvailable":true}""");

            await Assert.ThatAsync(() => this.client.GetSessionAsync(), Throws.InstanceOf<JsonException>().With.Message.Contains("not a User"));
        }

        [Test]
        public async Task VerifyThatAnErrorResponseThrowsWithItsStatusAndDescription([ValueSource(nameof(ErrorStatusCodes))] HttpStatusCode statusCode)
        {
            this.server.When(HttpMethod.Delete, $"{OrganizationsUri}/{OrganizationId}")
                .Respond(statusCode, JsonMediaType, """{"@type":"Error","description":"Constraint violated"}""");

            await Assert.ThatAsync(() => this.client.DeleteOrganizationAsync(OrganizationId), Throws.InstanceOf<FunctionalDataServiceException>()
                .With.Property(nameof(FunctionalDataServiceException.StatusCode)).EqualTo(statusCode)
                .And.Property(nameof(FunctionalDataServiceException.ErrorDescription)).EqualTo("Constraint violated")
                .And.Message.EqualTo("Constraint violated"));
        }

        [Test]
        public async Task VerifyThatAnErrorResponseWithoutAnErrorBodyThrowsWithItsStatusOnly([ValueSource(nameof(BodiesThatAreNotAnError))] string body)
        {
            this.server.When(HttpMethod.Get, OrganizationsUri)
                .Respond(HttpStatusCode.NotFound, "text/plain", body);

            await Assert.ThatAsync(() => this.client.GetOrganizationsAsync(), Throws.InstanceOf<FunctionalDataServiceException>()
                .With.Property(nameof(FunctionalDataServiceException.StatusCode)).EqualTo(HttpStatusCode.NotFound)
                .And.Property(nameof(FunctionalDataServiceException.ErrorDescription)).Null
                .And.Message.EqualTo("The server responded with status code 404 (NotFound)"));
        }

        [Test]
        public async Task VerifyThatAMalformedSuccessfulResponseThrows()
        {
            this.server.When(HttpMethod.Get, OrganizationsUri).Respond(JsonMediaType, "[{");

            await Assert.ThatAsync(() => this.client.GetOrganizationsAsync(), Throws.InstanceOf<JsonException>());
        }

        [Test]
        public async Task VerifyThatAnUnreachableServerThrows()
        {
            this.server.When(HttpMethod.Get, OrganizationsUri).Throw(new HttpRequestException("No connection could be made."));

            await Assert.ThatAsync(() => this.client.GetOrganizationsAsync(), Throws.InstanceOf<HttpRequestException>());
        }

        [Test]
        public async Task VerifyThatACancelledRequestThrows()
        {
            this.server.When(HttpMethod.Get, OrganizationsUri).Respond(JsonMediaType, "[]");

            using var cancellation = new CancellationTokenSource();
            await cancellation.CancelAsync();

            await Assert.ThatAsync(() => this.client.GetOrganizationsAsync(cancellationToken: cancellation.Token), Throws.InstanceOf<OperationCanceledException>());
        }

        [Test]
        public async Task VerifyThatANullRequestBodyIsRejected()
        {
            using (Assert.EnterMultipleScope())
            {
                await Assert.ThatAsync(() => this.client.UpdateOrganizationAsync(OrganizationId, null), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("organization"));
                await Assert.ThatAsync(() => this.client.CreateOrganizationAsync(null), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("things"));
            }
        }

        [TestCaseSource(nameof(QueryClientOperations))]
        public async Task VerifyThatEveryOperationSendsOneRequestCarryingItsIdentifiers(MethodInfo operation)
        {
            List<HttpRequestMessage> requests = [];

            this.server.When("*").Respond(request =>
            {
                requests.Add(request);

                return this.CreateResponse(operation.ReturnType);
            });

            var identifiers = new List<Guid>();
            var arguments = operation.GetParameters().Select(parameter => CreateArgument(parameter.ParameterType, identifiers)).ToArray();

            await Assert.ThatAsync(() => (Task)operation.Invoke(this.client, arguments), Throws.Nothing);

            var request = requests.Single();
            var path = request.RequestUri.AbsolutePath;
            var positions = identifiers.Select(identifier => path.IndexOf(identifier.ToString(), StringComparison.Ordinal)).ToArray();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(path, Does.StartWith("/fabric/mycelium/"), $"{operation.Name} is not sent beneath the server address.");
                Assert.That(positions, Is.All.GreaterThanOrEqualTo(0), $"{operation.Name} does not carry every identifier in its path.");
                Assert.That(positions, Is.Ordered.Ascending, $"{operation.Name} does not carry its identifiers in declaration order.");
                Assert.That(request.RequestUri.Query, Is.Empty, $"{operation.Name} sends an unset flag.");
            }
        }

        [Test]
        public async Task VerifyThatAnErrorDescriptionThatIsNotTextIsIgnored()
        {
            this.server.When(HttpMethod.Get, OrganizationsUri)
                .Respond(HttpStatusCode.BadRequest, JsonMediaType, """{"@type":"Error","description":42}""");

            await Assert.ThatAsync(() => this.client.GetOrganizationsAsync(), Throws.InstanceOf<FunctionalDataServiceException>()
                .With.Property(nameof(FunctionalDataServiceException.ErrorDescription)).Null);
        }

        [Test]
        public void VerifyThatConstructionRejectsNullArguments()
        {
            using var httpClient = new HttpClient();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => new FunctionalDataServiceClient(null, new DeSerializer(), new Serializer()), Throws.ArgumentNullException);
                Assert.That(() => new FunctionalDataServiceClient(httpClient, null, new Serializer()), Throws.ArgumentNullException);
                Assert.That(() => new FunctionalDataServiceClient(httpClient, new DeSerializer(), null), Throws.ArgumentNullException);
                Assert.That(() => new FunctionalDataServiceSession(null, true), Throws.ArgumentNullException);
            }
        }

        private static IEnumerable<TestCaseData> QueryClientOperations()
        {
            return typeof(IFunctionalDataServiceClient).GetMethods()
                .OrderBy(method => method.Name, StringComparer.Ordinal)
                .Select(method => new TestCaseData(method).SetArgDisplayNames(method.Name));
        }

        private static object CreateArgument(Type parameterType, List<Guid> identifiers)
        {
            if (parameterType == typeof(Guid))
            {
                var identifier = Guid.NewGuid();
                identifiers.Add(identifier);

                return identifier;
            }

            if (parameterType == typeof(bool))
            {
                return false;
            }

            if (parameterType == typeof(CancellationToken))
            {
                return CancellationToken.None;
            }

            if (parameterType.IsGenericType && parameterType.GetGenericTypeDefinition() == typeof(IReadOnlyList<>))
            {
                return Array.CreateInstance(parameterType.GetGenericArguments()[0], 0);
            }

            return Activator.CreateInstance(parameterType);
        }

        private HttpResponseMessage CreateResponse(Type returnType)
        {
            if (returnType == typeof(Task))
            {
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            }

            var body = returnType == typeof(Task<FunctionalDataServiceSession>)
                ? $$"""{"Account":{{this.Serialize(CreateUser())}},"PushAvailable":false}"""
                : "[]";

            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, JsonMediaType) };
        }

        private static Organization CreateOrganization(Guid id) => new() { Id = id, Name = $"Organization {id}", Description = "A tenant of the platform.", Policy = Guid.NewGuid() };

        private static User CreateUser() => new() { Id = UserId, Email = "user@mycelium.example.org", ExternalIdentifier = "keycloak-user", UserName = "user" };

        private string Serialize(IThing dto)
        {
            using var stream = new MemoryStream();

            this.serializer.Serialize(dto, stream, new JsonWriterOptions());

            return Encoding.UTF8.GetString(stream.ToArray());
        }

        private string Serialize(IEnumerable<IThing> dtos)
        {
            using var stream = new MemoryStream();

            this.serializer.Serialize(dtos, stream, new JsonWriterOptions());

            return Encoding.UTF8.GetString(stream.ToArray());
        }
    }
}
