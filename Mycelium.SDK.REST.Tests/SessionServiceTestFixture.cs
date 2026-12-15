// ------------------------------------------------------------------------------------------------
//  <copyright file="SessionServiceTestFixture.cs" company="Starion Group S.A.">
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
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;

    using ErrorOr;

    using Microsoft.Extensions.Logging;

    using Moq;

    using RichardSzalay.MockHttp;

    using SysML2.NET.Dal;
    using SysML2.NET.PSM;
    using SysML2.NET.Serializer.Json;

    using SySML2.NET.REST;

    using Branch = SysML2.NET.PSM.DTO.Branch;

    [TestFixture]
    public class SessionServiceTestFixture
    {
        private const string JsonMediaType = "application/json";

        private const string ProjectsUri = "http://localhost/api/projects";

        private const string FirstProjectId = "6f1d2c3a-0b4e-4c1a-9a51-6d2e8f0a1c01";

        private const string SecondProjectId = "6f1d2c3a-0b4e-4c1a-9a51-6d2e8f0a1c02";

        private static readonly Uri ServerAddress = new Uri("http://localhost/api");

        private static readonly string[] Failures = ["status", "json", "network", "timeout"];

        private static readonly string[] ProjectNames = ["Spacecraft Mission", "GroundStation-v2"];

        private MockHttpMessageHandler server;

        private Mock<IHttpClientFactory> httpClientFactory;

        private Mock<ILogger<SessionService>> logger;

        private Session session;

        private SessionService service;

        [SetUp]
        public void SetUp()
        {
            this.server = new MockHttpMessageHandler();
            this.httpClientFactory = new Mock<IHttpClientFactory>();
            this.httpClientFactory.Setup(factory => factory.CreateClient(It.IsAny<string>())).Returns(() => this.server.ToHttpClient());
            this.logger = new Mock<ILogger<SessionService>>();
            this.session = new Session(this.httpClientFactory.Object, new DeSerializer(), new Serializer(), new Assembler());
            this.service = new SessionService(this.session, this.logger.Object);
        }

        [TearDown]
        public async Task TearDown()
        {
            await this.service.DisposeAsync();
            this.server.Dispose();
        }

        [Test]
        public async Task VerifyThatOpeningReadsEveryPageOfProjectsAndKeepsTheServerAddress()
        {
            this.ExpectProjectPages();

            var opened = await this.service.OpenAsync(ServerAddress);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(opened.IsError, Is.False);
                Assert.That(opened.Value.Select(project => project.Name), Is.EqualTo(ProjectNames));
                Assert.That(this.service.ServerAddress, Is.EqualTo(ServerAddress));
                this.server.VerifyNoOutstandingExpectation();
            }
        }

        [Test]
        public async Task VerifyThatClosingDropsTheConnection()
        {
            this.ExpectProjectPages();
            await this.service.OpenAsync(ServerAddress);

            await this.service.CloseAsync();
            var projects = await this.service.GetProjectsAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(this.service.ServerAddress, Is.Null);
                Assert.That(projects.FirstError.Code, Is.EqualTo(SessionErrors.NotOpenCode));
            }
        }

        [Test]
        public async Task VerifyThatAFailedPageReturnsAnErrorAndLeavesNoConnection([ValueSource(nameof(Failures))] string failure, [Values(1, 2)] int failingPage)
        {
            if (failingPage == 1)
            {
                Fail(this.server.Expect(HttpMethod.Get, ProjectsUri).WithExactQueryString(string.Empty), failure);
            }
            else
            {
                this.server.Expect(HttpMethod.Get, ProjectsUri).WithExactQueryString(string.Empty).Respond(HttpStatusCode.OK, NextLink("page-2"), JsonMediaType, Projects(FirstProjectId, ProjectNames[0]));
                Fail(this.server.Expect(HttpMethod.Get, ProjectsUri).WithQueryString("page[after]", "page-2"), failure);
            }

            var opened = await this.service.OpenAsync(ServerAddress);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(opened.FirstError.Code, Is.EqualTo(SessionErrors.UnavailableCode));
                Assert.That(opened.FirstError.Metadata?[SessionErrors.ExceptionKey], Is.InstanceOf<Exception>(), "The error must carry the exception that caused it.");
                Assert.That(this.service.ServerAddress, Is.Null);
                Assert.That(this.session.Client, Is.Null);
            }
        }

        [Test]
        public async Task VerifyThatPagesThatRepeatAreRefused()
        {
            var requests = 0;
            this.server.When(HttpMethod.Get, ProjectsUri).Respond(_ =>
            {
                requests++;
                var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Projects(FirstProjectId, ProjectNames[0]), System.Text.Encoding.UTF8, JsonMediaType) };
                response.Headers.Add("Link", $"<{ProjectsUri}?page%5Bafter%5D=same>; rel=\"next\"");
                return response;
            });

            var opened = await this.service.OpenAsync(ServerAddress);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(opened.FirstError.Code, Is.EqualTo(SessionErrors.UnavailableCode));
                Assert.That(requests, Is.EqualTo(2));
            }
        }

        [Test]
        public async Task VerifyThatACancelledOpeningReturnsAnErrorAndLeavesNoConnection()
        {
            using var cancellation = new CancellationTokenSource();
            this.server.When(HttpMethod.Get, ProjectsUri).Respond(_ =>
            {
                cancellation.Cancel();
                throw new OperationCanceledException(cancellation.Token);
            });

            var opened = await this.service.OpenAsync(ServerAddress, cancellation.Token);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(opened.FirstError.Code, Is.EqualTo(SessionErrors.CancelledCode));
                Assert.That(opened.FirstError.Metadata[SessionErrors.ExceptionKey], Is.InstanceOf<OperationCanceledException>());
                Assert.That(this.service.ServerAddress, Is.Null);
            }
        }

        [Test]
        public void VerifyThatMisusedArgumentsAreRefused()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => new SessionService(null, this.logger.Object), Throws.ArgumentNullException);
                Assert.That(() => new SessionService(this.session, null), Throws.ArgumentNullException);
                Assert.That(() => this.service.OpenAsync(null), Throws.ArgumentNullException);
                Assert.That(() => this.service.OpenAsync(new Uri("api", UriKind.Relative)), Throws.ArgumentException);
                Assert.That(() => this.service.ExecuteAsync(null), Throws.ArgumentNullException);
                Assert.That(() => this.service.ReadAllAsync<Branch>(null), Throws.ArgumentNullException);
            }
        }

        [Test]
        public async Task VerifyThatProjectsAreReadWithTheQueryParametersOfTheCallerWithoutChangingThem()
        {
            this.ExpectProjectPages();
            await this.service.OpenAsync(ServerAddress);
            var parameters = new QueryParameters { PageSize = 5 };
            this.server.Expect(HttpMethod.Get, ProjectsUri).WithExactQueryString("page[size]=5").Respond(HttpStatusCode.OK, NextLink("page-2"), JsonMediaType, Projects(FirstProjectId, ProjectNames[0]));
            this.server.Expect(HttpMethod.Get, ProjectsUri).WithQueryString("page[size]", "5").WithQueryString("page[after]", "page-2").Respond(JsonMediaType, Projects(SecondProjectId, ProjectNames[1]));

            var projects = await this.service.GetProjectsAsync(parameters);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(projects.Value.Select(project => project.Name), Is.EqualTo(ProjectNames));
                Assert.That(parameters.PageAfter, Is.Null, "The query parameters of the caller must not be changed.");
                this.server.VerifyNoOutstandingExpectation();
            }
        }

        [TestCase(HttpStatusCode.OK, null)]
        [TestCase(HttpStatusCode.NotFound, SessionErrors.ProjectNotFoundCode)]
        [TestCase(HttpStatusCode.InternalServerError, SessionErrors.UnavailableCode)]
        public async Task VerifyThatAProjectIsReadFromTheServer(HttpStatusCode status, string expectedCode)
        {
            this.ExpectProjectPages();
            await this.service.OpenAsync(ServerAddress);
            var request = this.server.Expect(HttpMethod.Get, $"{ProjectsUri}/{FirstProjectId}");

            if (status == HttpStatusCode.OK)
            {
                request.Respond(JsonMediaType, Project(FirstProjectId, ProjectNames[0]));
            }
            else
            {
                request.Respond(status);
            }

            var project = await this.service.GetProjectAsync(Guid.Parse(FirstProjectId));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(project.IsError ? project.FirstError.Code : null, Is.EqualTo(expectedCode));
                Assert.That(project.IsError ? null : project.Value.Name, Is.EqualTo(status == HttpStatusCode.OK ? ProjectNames[0] : null));
                this.server.VerifyNoOutstandingExpectation();
            }
        }

        [Test]
        public async Task VerifyThatAnOperationRunsOnTheOpenSessionAndItsFailureIsReturned()
        {
            var beforeOpening = await this.service.ExecuteAsync((_, _) => Task.CompletedTask);
            this.ExpectProjectPages();
            await this.service.OpenAsync(ServerAddress);
            ISessionContext received = null;

            var succeeded = await this.service.ExecuteAsync((session, _) =>
            {
                received = session;
                return Task.CompletedTask;
            });

            var failed = await this.service.ExecuteAsync((_, _) => throw new InvalidOperationException("Broken operation"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(beforeOpening.FirstError.Code, Is.EqualTo(SessionErrors.NotOpenCode));
                Assert.That(succeeded.Value, Is.EqualTo(Result.Success));
                Assert.That(received.Client, Is.SameAs(this.session.Client));
                Assert.That(received.Assembler, Is.SameAs(this.session.Assembler));
                Assert.That(failed.FirstError.Code, Is.EqualTo(SessionErrors.FailedCode));
                Assert.That(failed.FirstError.Metadata[SessionErrors.ExceptionKey], Is.InstanceOf<InvalidOperationException>());
            }
        }

        [Test]
        public async Task VerifyThatEveryPageOfAnotherListIsReadWithTheQueryParametersOfTheCallerWithoutChangingThem()
        {
            var projectId = Guid.Parse(FirstProjectId);
            var branchesUri = $"{ProjectsUri}/{FirstProjectId}/branches";
            var beforeOpening = await this.service.ReadAllAsync((context, parameters, token) => context.Client.GetBranchesByProjectAsync(projectId, parameters, token));
            this.ExpectProjectPages();
            await this.service.OpenAsync(ServerAddress);
            var queryParameters = new QueryParameters { PageSize = 5 };
            var nextLink = new KeyValuePair<string, string>("Link", $"<{branchesUri}?page%5Bafter%5D=page-2>; rel=\"next\"");
            this.server.Expect(HttpMethod.Get, branchesUri).WithExactQueryString("page[size]=5").Respond(HttpStatusCode.OK, [nextLink], JsonMediaType, "[]");
            this.server.Expect(HttpMethod.Get, branchesUri).WithQueryString("page[size]", "5").WithQueryString("page[after]", "page-2").Respond(JsonMediaType, "[]");

            var branches = await this.service.ReadAllAsync((context, parameters, token) => context.Client.GetBranchesByProjectAsync(projectId, parameters, token), queryParameters);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(beforeOpening.FirstError.Code, Is.EqualTo(SessionErrors.NotOpenCode));
                Assert.That(branches.IsError, Is.False);
                Assert.That(queryParameters.PageAfter, Is.Null, "The query parameters of the caller must not be changed.");
                this.server.VerifyNoOutstandingExpectation();
            }
        }

        [Test]
        public async Task VerifyThatPageCallbacksCanAwaitBranchApplicationAndDetachedLoading()
        {
            this.ExpectProjectPages();
            await this.service.OpenAsync(ServerAddress);
            var project = Guid.Parse(FirstProjectId);
            var branch = Guid.NewGuid();
            var commit = Guid.NewGuid();
            var uri = $"{ProjectsUri}/{project}";
            this.server.Expect(HttpMethod.Get, $"{uri}/branches/{branch}").Respond(JsonMediaType, $$"""{"@type":"Branch","@id":"{{branch}}","head":null}""");
            this.server.Expect(HttpMethod.Get, $"{uri}/commits/{commit}/changes").Respond(JsonMediaType, "[]");
            var application = CommitApplication.Stale;
            (Guid ProjectId, Guid BranchId)? loaded = null;
            (Guid ProjectId, Guid CommitId)? advanced = null;

            var result = await this.service.ReadAllAsync<Branch>(async (context, _, token) =>
            {
                await context.LoadBranchHead(project, branch, token);
                loaded = context.CurrentBranch;
                application = await context.ApplyCommit(project, branch, commit, [], token);
                advanced = context.CurrentCommit;
                await context.LoadCommit(project, commit, token);
                return new PagedResult<Branch>();
            }).WaitAsync(TimeSpan.FromSeconds(10));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.IsError, Is.False);
                Assert.That(loaded, Is.EqualTo((project, branch)));
                Assert.That(application, Is.EqualTo(CommitApplication.Applied));
                Assert.That(advanced, Is.EqualTo((project, commit)));
                Assert.That(this.service.CurrentBranch, Is.Null);
                Assert.That(this.service.CurrentCommit, Is.EqualTo(advanced));
                this.server.VerifyNoOutstandingExpectation();
            }
        }

        [Test]
        public async Task VerifyThatReopeningPinsThePageClientAndRejectsLateMutationsAndFurtherPages()
        {
            this.ExpectProjectPages();
            await this.service.OpenAsync(ServerAddress);
            var original = this.service.Client;
            var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var resume = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var calls = 0;
            ISessionContext pinned = null;

            var reading = this.service.ReadAllAsync<Branch>(async (context, _, _) =>
            {
                calls++;
                pinned = context;
                entered.TrySetResult();
                await resume.Task;
                return new PagedResult<Branch> { Next = new Page("another") };
            });

            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
            this.ExpectProjectPages();
            var reopened = await this.service.OpenAsync(ServerAddress).WaitAsync(TimeSpan.FromSeconds(10));
            resume.SetResult();
            var result = await reading.WaitAsync(TimeSpan.FromSeconds(10));

            Assert.That(pinned, Is.Not.Null);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(reopened.IsError, Is.False);
                Assert.That(pinned.Client, Is.SameAs(original));
                Assert.That(this.service.Client, Is.Not.SameAs(original));
                Assert.That(pinned.CurrentBranch, Is.Null);
                Assert.That(pinned.CurrentCommit, Is.Null);
                Assert.That(() => pinned.Assembler, Throws.InvalidOperationException);
                Assert.That(calls, Is.EqualTo(1));
                Assert.That(result.FirstError.Code, Is.EqualTo(SessionErrors.StaleCode));
            }

            await Assert.ThatAsync(() => pinned.LoadCommit(Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None), Throws.InstanceOf<OperationCanceledException>());
            this.server.VerifyNoOutstandingExpectation();
        }

        [Test]
        public async Task VerifyThatProjectReadsDoNotBlockMutationsOrReturnDataFromARetiredConnection()
        {
            this.ExpectProjectPages();
            await this.service.OpenAsync(ServerAddress);
            var single = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
            var many = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
            var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var count = 0;

            Task<HttpResponseMessage> HoldAsync(Task<HttpResponseMessage> response)
            {
                if (Interlocked.Increment(ref count) == 2)
                {
                    started.TrySetResult();
                }

                return response;
            }

            this.server.Expect(HttpMethod.Get, ProjectsUri).Respond(_ => HoldAsync(many.Task));
            this.server.Expect(HttpMethod.Get, $"{ProjectsUri}/{FirstProjectId}").Respond(_ => HoldAsync(single.Task));
            var projects = this.service.GetProjectsAsync();
            var project = this.service.GetProjectAsync(Guid.Parse(FirstProjectId));

            try
            {
                await started.Task.WaitAsync(TimeSpan.FromSeconds(10));
                this.ExpectProjectPages();
                var opened = await this.service.OpenAsync(ServerAddress).WaitAsync(TimeSpan.FromSeconds(10));
                Assert.That(opened.IsError, Is.False);
            }
            finally
            {
                many.TrySetResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Projects(FirstProjectId, "Old"), System.Text.Encoding.UTF8, JsonMediaType) });
                single.TrySetResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Project(FirstProjectId, "Old"), System.Text.Encoding.UTF8, JsonMediaType) });
            }

            var listResult = await projects;
            var singleResult = await project;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(listResult.FirstError.Code, Is.AnyOf(SessionErrors.StaleCode, SessionErrors.NotOpenCode));
                Assert.That(singleResult.FirstError.Code, Is.AnyOf(SessionErrors.StaleCode, SessionErrors.NotOpenCode));
                this.server.VerifyNoOutstandingExpectation();
            }
        }

        [Test]
        public async Task VerifyThatCloseCancelsAnOpeningAndOnlyPublishesTheReplacement()
        {
            var native = new Mock<ISession>(MockBehavior.Strict);
            var client = new Mock<IPsmApiClient>(MockBehavior.Strict);
            var entered = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
            var opening = new TaskCompletionSource<PagedResult<SysML2.NET.PSM.DTO.Project>>(TaskCreationOptions.RunContinuationsAsynchronously);
            native.SetupGet(session => session.Client).Returns(client.Object);
            native.Setup(session => session.Open(ServerAddress, It.IsAny<CancellationToken>())).Returns((Uri _, CancellationToken token) =>
            {
                entered.SetResult(token);
                return opening.Task;
            });
            native.Setup(session => session.Close());
            var replacement = new Uri("http://localhost/other");
            native.Setup(session => session.Open(replacement, It.IsAny<CancellationToken>())).ReturnsAsync(new PagedResult<SysML2.NET.PSM.DTO.Project>());
            await using var service = new SessionService(native.Object, this.logger.Object);
            var first = service.OpenAsync(ServerAddress);
            var retrieval = await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
            service.Close();
            var second = service.OpenAsync(replacement);

            try
            {
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(retrieval.IsCancellationRequested, Is.True);
                    Assert.That(service.ServerAddress, Is.Null);
                    Assert.That(second.IsCompleted, Is.False);
                    native.Verify(session => session.Close(), Times.Never);
                }
            }
            finally
            {
                opening.TrySetResult(new PagedResult<SysML2.NET.PSM.DTO.Project>());
            }

            var retired = await first;
            var reopened = await second;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(retired.FirstError.Code, Is.EqualTo(SessionErrors.ClosedCode));
                Assert.That(reopened.IsError, Is.False);
                Assert.That(service.ServerAddress, Is.EqualTo(replacement));
                native.Verify(session => session.Close(), Times.Once);
            }
        }

        [Test]
        public async Task VerifyThatCancelledClosureDoesNotRetireTheConnection()
        {
            this.ExpectProjectPages();
            await this.service.OpenAsync(ServerAddress);
            var result = await this.service.CloseAsync(new CancellationToken(true));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.FirstError.Code, Is.EqualTo(SessionErrors.CancelledCode));
                Assert.That(this.service.ServerAddress, Is.EqualTo(ServerAddress));
            }
        }

        [Test]
        public async Task VerifyThatCloseCancelsActiveModelRetrievalAndSkipsTheWaitingLoad()
        {
            var project = Guid.Parse(FirstProjectId);
            var branch = Guid.NewGuid();
            var commit = Guid.NewGuid();
            var entered = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
            var resume = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var delivered = false;
            using var caller = new CancellationTokenSource();
            var native = new Mock<ISession>(MockBehavior.Strict);
            native.SetupGet(session => session.Client).Returns(new Mock<IPsmApiClient>(MockBehavior.Strict).Object);
            native.SetupGet(session => session.CurrentBranch).Returns((project, branch));
            native.Setup(session => session.Open(ServerAddress, It.IsAny<CancellationToken>())).ReturnsAsync(new PagedResult<SysML2.NET.PSM.DTO.Project>());
            native.Setup(session => session.Close());
            native.Setup(session => session.ApplyCommit(project, branch, commit, It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()))
                .Returns(async (Guid _, Guid _, Guid _, IReadOnlyList<Guid> _, CancellationToken token) =>
                {
                    entered.SetResult(token);
                    await resume.Task;
                    token.ThrowIfCancellationRequested();
                    return CommitApplication.Applied;
                });

            await using var service = new SessionService(native.Object, this.logger.Object);
            await service.OpenAsync(ServerAddress);
            var active = service.ApplyBranchCommitAsync(project, branch, commit, [], () => delivered = true, caller.Token);
            var linked = await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
            var waiting = service.ExecuteAsync((context, token) => context.LoadCommit(project, commit, token));
            service.Close();
            var closing = service.CloseAsync();

            try
            {
                var skipped = await waiting.WaitAsync(TimeSpan.FromSeconds(10));

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(caller.IsCancellationRequested, Is.False);
                    Assert.That(linked.IsCancellationRequested, Is.True);
                    Assert.That(skipped.FirstError.Code, Is.EqualTo(SessionErrors.ClosedCode));
                    Assert.That(closing.IsCompleted, Is.False);
                    Assert.That(service.ServerAddress, Is.Null);
                    native.Verify(session => session.Close(), Times.Never);
                }
            }
            finally
            {
                resume.TrySetResult();
            }

            var result = await active;
            var closed = await closing;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.FirstError.Code, Is.EqualTo(SessionErrors.ClosedCode));
                Assert.That(closed.IsError, Is.False);
                native.Verify(session => session.Close(), Times.Once);
                Assert.That(delivered, Is.False);
                native.Verify(session => session.LoadCommit(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
            }
        }

        [Test]
        public async Task VerifyThatBranchApplicationRequiresParentsAndACompletionCallback()
        {
            var project = Guid.Parse(FirstProjectId);
            var branch = Guid.NewGuid();
            var commit = Guid.NewGuid();
            await Assert.ThatAsync(() => this.service.ApplyBranchCommitAsync(project, branch, commit, null, () => { }, CancellationToken.None), Throws.ArgumentNullException);
            await Assert.ThatAsync(() => this.service.ApplyBranchCommitAsync(project, branch, commit, [], null, CancellationToken.None), Throws.ArgumentNullException);
        }

        [Test]
        public async Task VerifyThatNativeCloseFailureDoesNotRepublishTheConnection()
        {
            var native = new Mock<ISession>(MockBehavior.Strict);
            native.SetupGet(session => session.Client).Returns(new Mock<IPsmApiClient>(MockBehavior.Strict).Object);
            native.Setup(session => session.Open(ServerAddress, It.IsAny<CancellationToken>())).ReturnsAsync(new PagedResult<SysML2.NET.PSM.DTO.Project>());
            var failure = new InvalidOperationException("Close failed");
            native.Setup(session => session.Close()).Throws(failure);
            await using var service = new SessionService(native.Object, this.logger.Object);
            var opened = await service.OpenAsync(ServerAddress);
            Assert.That(opened.IsError, Is.False);

            var closed = await service.CloseAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(closed.FirstError.Code, Is.EqualTo(SessionErrors.FailedCode));
                Assert.That(closed.FirstError.Metadata[SessionErrors.ExceptionKey], Is.SameAs(failure));
                Assert.That(service.ServerAddress, Is.Null);
                native.Verify(session => session.Close(), Times.Once);
            }
        }

        private static string Project(string projectId, string name) => $"{{\"@id\":\"{projectId}\",\"@type\":\"Project\",\"alias\":[],\"created\":\"2026-11-14T13:11:08.148Z\",\"defaultBranch\":{{\"@id\":\"{projectId.Substring(0, 35)}b\"}},\"description\":\"A model\",\"name\":\"{name}\"}}";

        private static string Projects(string projectId, string name) => $"[{Project(projectId, name)}]";

        private static KeyValuePair<string, string>[] NextLink(string cursor) => [new KeyValuePair<string, string>("Link", $"<{ProjectsUri}?page%5Bafter%5D={cursor}>; rel=\"next\"")];

        private void ExpectProjectPages()
        {
            this.server.Expect(HttpMethod.Get, ProjectsUri).WithExactQueryString(string.Empty).Respond(HttpStatusCode.OK, NextLink("page-2"), JsonMediaType, Projects(FirstProjectId, ProjectNames[0]));
            this.server.Expect(HttpMethod.Get, ProjectsUri).WithQueryString("page[after]", "page-2").Respond(JsonMediaType, Projects(SecondProjectId, ProjectNames[1]));
        }

        private static void Fail(MockedRequest request, string failure)
        {
            switch (failure)
            {
                case "status":
                    request.Respond(HttpStatusCode.InternalServerError);
                    break;
                case "json":
                    request.Respond(JsonMediaType, "{ not json");
                    break;
                case "network":
                    request.Throw(new HttpRequestException("No such host"));
                    break;
                default:
                    request.Throw(new TaskCanceledException("Timed out"));
                    break;
            }
        }
    }
}
