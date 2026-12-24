// ------------------------------------------------------------------------------------------------
//  <copyright file="CommitServiceHttpTestFixture.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.REST.Tests
{
    using System;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text;
    using System.Text.Json;
    using System.Threading.Tasks;

    using Microsoft.Extensions.Logging.Abstractions;

    using Moq;

    using RichardSzalay.MockHttp;

    using SysML2.NET.Core.DTO.Kernel.Packages;
    using SysML2.NET.Dal;
    using SysML2.NET.REST.Exceptions;
    using SysML2.NET.Serializer.Json;

    using SySML2.NET.REST;

    [TestFixture]
    public class CommitServiceHttpTestFixture
    {
        private static readonly Uri ServerAddress = new Uri("http://localhost/api");

        private static readonly TestCaseData[] ResponseCases =
        [
            new(HttpStatusCode.BadRequest, SessionErrors.RejectedCode),
            new(HttpStatusCode.Conflict, SessionErrors.RejectedCode),
            new(HttpStatusCode.PreconditionFailed, SessionErrors.RejectedCode),
            new(HttpStatusCode.UnprocessableEntity, SessionErrors.RejectedCode),
            new(HttpStatusCode.Unauthorized, SessionErrors.UnavailableCode),
            new(HttpStatusCode.Forbidden, SessionErrors.UnavailableCode),
            new(HttpStatusCode.NotFound, SessionErrors.UnavailableCode),
            new(HttpStatusCode.TooManyRequests, SessionErrors.UnavailableCode),
            new(HttpStatusCode.InternalServerError, SessionErrors.UnavailableCode)
        ];

        private MockHttpMessageHandler server;

        private Session connection;

        private SessionService session;

        private CommitService service;

        private Guid projectId;

        private Guid branchId;

        private string commitsUri;

        [SetUp]
        public async Task SetUp()
        {
            this.projectId = Guid.NewGuid();
            this.branchId = Guid.NewGuid();
            this.commitsUri = $"http://localhost/api/projects/{this.projectId}/commits";
            this.server = new MockHttpMessageHandler();
            var factory = new Mock<IHttpClientFactory>(MockBehavior.Strict);
            factory.Setup(factory => factory.CreateClient(It.IsAny<string>())).Returns(() => this.server.ToHttpClient());
            this.connection = new Session(factory.Object, new DeSerializer(), new Serializer(), new Assembler());
            this.session = new SessionService(this.connection, NullLogger<SessionService>.Instance);
            this.service = new CommitService(this.session);
            this.server.Expect(HttpMethod.Get, "http://localhost/api/projects").Respond("application/json", "[]");

            var opened = await this.session.OpenAsync(ServerAddress);

            Assert.That(opened.IsError, Is.False);
        }

        [TearDown]
        public async Task TearDown()
        {
            await this.session.DisposeAsync();
            this.server.Dispose();
        }

        [Test]
        public async Task VerifyThatTheDeletionPayloadIsSerializedAsAnExplicitNull()
        {
            var deletedId = Guid.NewGuid();
            var updatedId = Guid.NewGuid();
            var commitId = Guid.NewGuid();
            var changes = new ChangeSet([deletedId, updatedId]);
            changes.Delete(deletedId);
            changes.Put(new Package { Id = updatedId, ElementId = updatedId.ToString(), DeclaredName = "Old" });
            changes.Put(new Package { Id = updatedId, ElementId = updatedId.ToString(), DeclaredName = "Updated" });
            string body = null;
            var requests = 0;
            this.server.Expect(HttpMethod.Post, this.commitsUri).WithQueryString("branchId", this.branchId.ToString()).Respond(async request =>
            {
                requests++;
                body = await request.Content.ReadAsStringAsync();
                return new HttpResponseMessage(HttpStatusCode.Created)
                {
                    Content = new StringContent($"{{\"@type\":\"Commit\",\"@id\":\"{commitId}\"}}", Encoding.UTF8, "application/json")
                };
            });

            var result = await this.service.CommitAsync(this.projectId, this.branchId, changes, "Bulk edit");

            Assert.That(result.IsError, Is.False);
            using var json = JsonDocument.Parse(body);
            var entries = json.RootElement.GetProperty("change").EnumerateArray().ToArray();
            Assert.That(entries, Has.Length.EqualTo(2), "Only the deletion and the last update should be serialized.");
            var deleted = entries.Single(entry => entry.GetProperty("identity").GetProperty("@id").GetGuid() == deletedId);
            var updated = entries.Single(entry => entry.GetProperty("identity").GetProperty("@id").GetGuid() == updatedId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Value.Id, Is.EqualTo(commitId));
                Assert.That(requests, Is.EqualTo(1));
                Assert.That(json.RootElement.GetProperty("description").GetString(), Is.EqualTo("Bulk edit"));
                Assert.That(deleted.GetProperty("payload").ValueKind, Is.EqualTo(JsonValueKind.Null));
                Assert.That(updated.GetProperty("payload").GetProperty("declaredName").GetString(), Is.EqualTo("Updated"));
                Assert.That(changes.Count, Is.EqualTo(2));
                Assert.That(this.connection.CurrentCommit, Is.Null);
                this.server.VerifyNoOutstandingExpectation();
            }
        }

        [Test]
        public async Task VerifyThatReopeningDoesNotLoseTheOriginalCommitResponseOrRetryTheWrite()
        {
            var commitId = Guid.NewGuid();
            var changes = new ChangeSet();
            changes.Delete(Guid.NewGuid());
            var replacement = new Uri("http://localhost/replacement");
            var accepted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var respond = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var post = this.server.Expect(HttpMethod.Post, this.commitsUri).WithQueryString("branchId", this.branchId.ToString()).Respond(async _ =>
            {
                accepted.SetResult();
                await respond.Task;
                return new HttpResponseMessage(HttpStatusCode.Created)
                {
                    Content = new StringContent($$"""{"@type":"Commit","@id":"{{commitId}}"}""", Encoding.UTF8, "application/json")
                };
            });

            var writing = this.service.CommitAsync(this.projectId, this.branchId, changes, "Edit");

            try
            {
                await accepted.Task.WaitAsync(TimeSpan.FromSeconds(10));
                this.server.Expect(HttpMethod.Get, $"{replacement}/projects").Respond("application/json", "[]");
                var opened = await this.session.OpenAsync(replacement).WaitAsync(TimeSpan.FromSeconds(10));
                Assert.That(opened.IsError, Is.False);
            }
            finally
            {
                respond.TrySetResult();
            }

            var result = await writing.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.That(result.IsError, Is.False, result.FirstError.Code);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Value.Id, Is.EqualTo(commitId));
                Assert.That(this.server.GetMatchCount(post), Is.EqualTo(1));
                Assert.That(this.server.GetMatchCount(this.server.Fallback), Is.Zero);
                Assert.That(this.session.ServerAddress, Is.EqualTo(replacement));
                Assert.That(this.session.CurrentCommit, Is.Null);
                Assert.That(changes.Count, Is.EqualTo(1));
                this.server.VerifyNoOutstandingExpectation();
            }
        }

        [TestCaseSource(nameof(ResponseCases))]
        public async Task VerifyThatRealClientErrorResponsesReceiveTheExpectedSessionCode(HttpStatusCode status, string expectedCode)
        {
            var changes = new ChangeSet();
            changes.Delete(Guid.NewGuid());
            const string message = "The server declined this request.";
            this.server.Expect(HttpMethod.Post, this.commitsUri).WithQueryString("branchId", this.branchId.ToString())
                .Respond(status, "application/json", $"{{\"@type\":\"Error\",\"description\":\"{message}\"}}");

            var result = await this.service.CommitAsync(this.projectId, this.branchId, changes, "Delete");

            Assert.That(result.IsError, Is.True);
            var cause = result.FirstError.Metadata[SessionErrors.ExceptionKey];
            Assert.That(cause, Is.TypeOf<PsmApiException>());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.FirstError.Code, Is.EqualTo(expectedCode));
                Assert.That(((PsmApiException)cause).StatusCode, Is.EqualTo(status));
                Assert.That(((PsmApiException)cause).Error.Description, Is.EqualTo(message));
                Assert.That(changes.Count, Is.EqualTo(1));
                this.server.VerifyNoOutstandingExpectation();
            }

            if (expectedCode == SessionErrors.RejectedCode)
            {
                Assert.That(result.FirstError.Description, Is.EqualTo(message));
            }
        }
    }
}
