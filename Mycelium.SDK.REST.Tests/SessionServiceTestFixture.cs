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
    using SysML2.NET.REST.Exceptions;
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

            this.service.Close();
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

            await this.VerifyDisconnectedAndReopenAsync();
        }

        [Test]
        public async Task VerifyThatPagesThatRepeatAreRefused()
        {
            this.logger.Setup(x => x.IsEnabled(LogLevel.Warning)).Returns(true);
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
                Assert.That(opened.FirstError.Metadata[SessionErrors.ExceptionKey], Is.TypeOf<RepeatedPageCursorException>());
                Assert.That(requests, Is.EqualTo(2));
                this.VerifyWarning(opened.FirstError);
            }
        }

        [Test]
        public async Task VerifyThatRepeatedPagesAreClassifiedByExceptionTypeRatherThanMessage()
        {
            this.ExpectProjectPages();
            var opened = await this.service.OpenAsync(ServerAddress);
            Assert.That(opened.IsError, Is.False);
            this.logger.Setup(x => x.IsEnabled(LogLevel.Warning)).Returns(true);
            var repeated = new RepeatedPageCursorException("A cursor was seen twice.");
            var unrelated = new InvalidOperationException("The server linked a page that it already returned.");

            var unavailable = await this.service.ExecuteAsync((_, _) => throw repeated);
            var failed = await this.service.ExecuteAsync((_, _) => throw unrelated);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(unavailable.FirstError.Code, Is.EqualTo(SessionErrors.UnavailableCode));
                Assert.That(unavailable.FirstError.Metadata[SessionErrors.ExceptionKey], Is.SameAs(repeated));
                this.VerifyWarning(unavailable.FirstError);
                Assert.That(failed.FirstError.Code, Is.EqualTo(SessionErrors.FailedCode));
                Assert.That(failed.FirstError.Metadata[SessionErrors.ExceptionKey], Is.SameAs(unrelated));
                this.VerifyWarning(failed.FirstError);
            }
        }

        [Test]
        public async Task VerifyThatACancelledOpeningReturnsAnErrorAndLeavesNoConnection()
        {
            using var cancellation = new CancellationTokenSource();
            CancellationToken lifetime = default;
            this.server.Expect(HttpMethod.Get, ProjectsUri).Respond(_ =>
            {
                lifetime = this.service.State.Lifetime;
                cancellation.Cancel();
                throw new OperationCanceledException(cancellation.Token);
            });

            var opened = await this.service.OpenAsync(ServerAddress, cancellation.Token);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(opened.FirstError.Code, Is.EqualTo(SessionErrors.CancelledCode));
                Assert.That(opened.FirstError.Metadata[SessionErrors.ExceptionKey], Is.InstanceOf<OperationCanceledException>());
                Assert.That(this.service.ServerAddress, Is.Null);
                Assert.That(lifetime.IsCancellationRequested, Is.True);
            }

            await this.VerifyDisconnectedAndReopenAsync();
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
            var beforeOpening = await this.service.ReadAllAsync((context, parameters, token) => context.Client.GetBranchesByProjectAsync(projectId, parameters, cancellationToken: token));
            this.ExpectProjectPages();
            await this.service.OpenAsync(ServerAddress);
            var queryParameters = new QueryParameters { PageSize = 5 };
            var nextLink = new KeyValuePair<string, string>("Link", $"<{branchesUri}?page%5Bafter%5D=page-2>; rel=\"next\"");
            this.server.Expect(HttpMethod.Get, branchesUri).WithExactQueryString("page[size]=5").Respond(HttpStatusCode.OK, [nextLink], JsonMediaType, "[]");
            this.server.Expect(HttpMethod.Get, branchesUri).WithQueryString("page[size]", "5").WithQueryString("page[after]", "page-2").Respond(JsonMediaType, "[]");

            var branches = await this.service.ReadAllAsync((context, parameters, token) => context.Client.GetBranchesByProjectAsync(projectId, parameters, cancellationToken: token), queryParameters);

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
                Assert.That(this.session.CurrentBranch, Is.Null);
                Assert.That(this.service.CurrentCommit, Is.EqualTo(advanced));
                this.server.VerifyNoOutstandingExpectation();
            }
        }

        [Test]
        public async Task VerifyThatReopeningPinsThePageClientAndRejectsLateMutationsAndFurtherPages()
        {
            this.ExpectProjectPages();
            await this.service.OpenAsync(ServerAddress);
            var original = this.session.Client;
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
                Assert.That(this.session.Client, Is.Not.SameAs(original));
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
            await using var sut = new SessionService(native.Object, this.logger.Object);
            var first = sut.OpenAsync(ServerAddress);
            var retrieval = await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
            sut.Close();
            var second = sut.OpenAsync(replacement);

            try
            {
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(retrieval.IsCancellationRequested, Is.True);
                    Assert.That(sut.ServerAddress, Is.Null);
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
                Assert.That(sut.ServerAddress, Is.EqualTo(replacement));
                native.Verify(session => session.Close(), Times.Once);
            }
        }

        [Test]
        public async Task VerifyThatCancelledMutationDoesNotRetireTheConnection()
        {
            this.ExpectProjectPages();
            await this.service.OpenAsync(ServerAddress);
            var result = await this.service.MutateAsync<int>((_, _) => throw new AssertionException("Cancelled work ran."), new CancellationToken(true));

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
            native.SetupGet(session => session.CurrentCommit).Returns(((Guid, Guid)?)null);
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

            await using var sut = new SessionService(native.Object, this.logger.Object);
            await sut.OpenAsync(ServerAddress);
            var active = sut.MutateAsync<CommitApplication>(async (context, token) =>
            {
                var outcome = await context.ApplyCommit(project, branch, commit, [], token);
                delivered = true;
                return outcome;
            }, caller.Token);
            var linked = await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
            var waiting = sut.ExecuteAsync((context, token) => context.LoadCommit(project, commit, token));
            sut.Close();
            var closing = sut.DisposeAsync().AsTask();

            try
            {
                var skipped = await waiting.WaitAsync(TimeSpan.FromSeconds(10));

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(caller.IsCancellationRequested, Is.False);
                    Assert.That(linked.IsCancellationRequested, Is.True);
                    Assert.That(skipped.FirstError.Code, Is.EqualTo(SessionErrors.ClosedCode));
                    Assert.That(closing.IsCompleted, Is.False);
                    Assert.That(sut.ServerAddress, Is.Null);
                    native.Verify(session => session.Close(), Times.Never);
                }
            }
            finally
            {
                resume.TrySetResult();
            }

            var result = await active;
            await closing;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.FirstError.Code, Is.EqualTo(SessionErrors.ClosedCode));
                native.Verify(session => session.Close(), Times.Once);
                Assert.That(delivered, Is.False);
                native.Verify(session => session.LoadCommit(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
            }
        }

        [Test]
        public void VerifyThatMutationRequiresACallback()
        {
            Assert.That(() => this.service.MutateAsync<int>(null), Throws.ArgumentNullException);
        }

        [Test]
        public async Task VerifyThatNativeCloseFailureDoesNotRepublishTheConnection()
        {
            var native = new Mock<ISession>(MockBehavior.Strict);
            native.SetupGet(session => session.Client).Returns(new Mock<IPsmApiClient>(MockBehavior.Strict).Object);
            native.Setup(session => session.Open(ServerAddress, It.IsAny<CancellationToken>())).ReturnsAsync(new PagedResult<SysML2.NET.PSM.DTO.Project>());
            var failure = new InvalidOperationException("Close failed");
            native.Setup(session => session.Close()).Throws(failure);
            this.logger.Setup(x => x.IsEnabled(LogLevel.Warning)).Returns(true);
            var sut = new SessionService(native.Object, this.logger.Object);
            await using (sut)
            {
                var opened = await sut.OpenAsync(ServerAddress);
                Assert.That(opened.IsError, Is.False);
                sut.Close();
            }

            using (Assert.EnterMultipleScope())
            {
                this.VerifyWarning(SessionErrors.Failed(failure));
                Assert.That(sut.ServerAddress, Is.Null);
                native.Verify(session => session.Close(), Times.Once);
            }
        }

        [Test]
        public async Task VerifyThatReaderMutationsPublishBeforeReturningAndCannotEscapeTheCallback()
        {
            this.ExpectProjectPages();
            await this.service.OpenAsync(ServerAddress);
            var project = Guid.Parse(FirstProjectId);
            var branch = Guid.NewGuid();
            var commit = Guid.NewGuid();
            var uri = $"{ProjectsUri}/{project}";
            this.server.Expect(HttpMethod.Get, $"{uri}/branches/{branch}").Respond(JsonMediaType, $$"""{"@type":"Branch","@id":"{{branch}}","head":null}""");
            this.server.Expect(HttpMethod.Get, $"{uri}/commits/{commit}/changes").Respond(JsonMediaType, "[]");
            ISessionContext direct = null;
            (Guid ProjectId, Guid CommitId)? observed = null;
            var result = await this.service.MutateAsync<CommitApplication>(async (context, token) =>
            {
                direct = context;
                await context.LoadBranchHead(project, branch, token);
                var outcome = await context.ApplyCommit(project, branch, commit, [], token);
                observed = this.service.CurrentCommit;
                return outcome;
            }).WaitAsync(TimeSpan.FromSeconds(10));

            Assert.That(result.IsError, Is.False);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Value, Is.EqualTo(CommitApplication.Applied));
                Assert.That(observed, Is.EqualTo((project, commit)));
                Assert.That(direct, Is.Not.InstanceOf<ISession>());
                Assert.That(this.service, Is.Not.InstanceOf<ISessionContext>());
            }

            await Assert.ThatAsync(() => direct.LoadBranchHead(project, branch, CancellationToken.None), Throws.InstanceOf<OperationCanceledException>());
            this.server.VerifyNoOutstandingExpectation();
        }

        [Test]
        public async Task VerifyThatReentrantOpeningDuringCancellationSupersedesOnlyThePendingReplacement()
        {
            var native = new Mock<ISession>(MockBehavior.Strict);
            var pending = new Uri("http://localhost/pending");
            var replacement = new Uri("http://localhost/replacement");
            var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Task<ErrorOr<IReadOnlyList<SysML2.NET.PSM.DTO.Project>>> reopened = null;
            var order = new List<string>();
            native.SetupGet(x => x.Client).Returns(Mock.Of<IPsmApiClient>());
            native.Setup(x => x.Open(ServerAddress, It.IsAny<CancellationToken>())).ReturnsAsync(new PagedResult<SysML2.NET.PSM.DTO.Project>());
            native.Setup(x => x.Open(replacement, It.IsAny<CancellationToken>())).Callback(() => order.Add("open"))
                .ReturnsAsync(new PagedResult<SysML2.NET.PSM.DTO.Project>());
            native.Setup(x => x.Close()).Callback(() => order.Add("close"));
            await using var sut = new SessionService(native.Object, this.logger.Object);
            await sut.OpenAsync(ServerAddress);
            var active = sut.MutateAsync<int>(async (_, token) =>
            {
                using var registered = token.Register(() => reopened = sut.OpenAsync(replacement));
                entered.SetResult();
                await release.Task;
                token.ThrowIfCancellationRequested();
                return 1;
            });

            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
            var superseded = sut.OpenAsync(pending);

            try
            {
                var skipped = await superseded.WaitAsync(TimeSpan.FromSeconds(10));
                Assert.That(skipped.FirstError.Code, Is.EqualTo(SessionErrors.ClosedCode));
                Assert.That(sut.ServerAddress, Is.Null);
                native.Verify(x => x.Close(), Times.Never);
            }
            finally
            {
                release.SetResult();
            }

            var retired = await active.WaitAsync(TimeSpan.FromSeconds(10));
            var opened = await reopened.WaitAsync(TimeSpan.FromSeconds(10));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(retired.FirstError.Code, Is.EqualTo(SessionErrors.ClosedCode));
                Assert.That(opened.IsError, Is.False);
                Assert.That(sut.ServerAddress, Is.EqualTo(replacement));
                Assert.That(order, Is.EqualTo<string[]>(["close", "open"]), "A skipped opening must not close the replacement or duplicate cleanup.");
                native.Verify(x => x.Open(pending, It.IsAny<CancellationToken>()), Times.Never);
            }
        }

        [Test]
        public async Task VerifyThatDirectMutationsCannotOverlapOrOutliveTheirReader()
        {
            var native = new Mock<ISession>(MockBehavior.Strict);
            var project = Guid.NewGuid();
            var commit = Guid.NewGuid();
            var entered = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var returned = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            native.SetupGet(x => x.Client).Returns(Mock.Of<IPsmApiClient>());
            native.SetupGet(x => x.CurrentCommit).Returns((project, commit));
            native.SetupGet(x => x.CurrentBranch).Returns(((Guid, Guid)?)null);
            native.Setup(x => x.Open(ServerAddress, It.IsAny<CancellationToken>())).ReturnsAsync(new PagedResult<SysML2.NET.PSM.DTO.Project>());
            native.Setup(x => x.Close());
            native.Setup(x => x.LoadCommit(project, commit, It.IsAny<CancellationToken>())).Returns((Guid _, Guid _, CancellationToken token) =>
            {
                entered.SetResult(token);
                return release.Task;
            });

            await using var sut = new SessionService(native.Object, this.logger.Object);
            await sut.OpenAsync(ServerAddress);
            Task loading = null;
            var active = sut.MutateAsync<int>(async (context, token) =>
            {
                loading = context.LoadCommit(project, commit, CancellationToken.None);
                await Assert.ThatAsync(() => context.LoadCommit(project, commit, token), Throws.InvalidOperationException);
                returned.SetResult();
                return 1;
            });

            try
            {
                var linked = await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
                await returned.Task.WaitAsync(TimeSpan.FromSeconds(10));
                sut.Close();
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(linked.IsCancellationRequested, Is.True);
                    Assert.That(active.IsCompleted, Is.False);
                    native.Verify(x => x.Close(), Times.Never);
                }
            }
            finally
            {
                release.SetResult();
            }

            await Assert.ThatAsync(() => loading, Throws.InstanceOf<OperationCanceledException>());
            await active.WaitAsync(TimeSpan.FromSeconds(10));
            native.Verify(x => x.LoadCommit(project, commit, It.IsAny<CancellationToken>()), Times.Once);
            Assert.That(sut.CurrentCommit, Is.Null);
        }

        [Test]
        public async Task VerifyThatAnIndependentOpeningTimeoutKeepsItsDiagnosticsAndTheQueueRecovers()
        {
            this.logger.Setup(x => x.IsEnabled(LogLevel.Warning)).Returns(true);
            var timeout = new TaskCanceledException("Transport deadline expired", new TimeoutException(), new CancellationToken(true));
            this.server.Expect(HttpMethod.Get, ProjectsUri).Throw(timeout);

            var failed = await this.service.OpenAsync(ServerAddress);
            Assert.That(failed.IsError, Is.True);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(failed.FirstError.Code, Is.EqualTo(SessionErrors.UnavailableCode));
                Assert.That(failed.FirstError.Metadata[SessionErrors.ExceptionKey], Is.SameAs(timeout));
                this.VerifyWarning(SessionErrors.Unavailable(timeout));
            }

            await this.VerifyDisconnectedAndReopenAsync();
        }

        [Test]
        public async Task VerifyThatPreCancelledOpeningNeverRequestsProjectsOrLeavesALifetime()
        {
            var failed = await this.service.OpenAsync(ServerAddress, new CancellationToken(true));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(failed.FirstError.Code, Is.EqualTo(SessionErrors.CancelledCode));
                Assert.That(this.server.GetMatchCount(this.server.Fallback), Is.Zero);
            }

            await this.VerifyDisconnectedAndReopenAsync();
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task VerifyThatAFailedOpeningCannotReplaceANewerConnectionOrUndoDisposal(bool dispose)
        {
            var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var response = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
            this.server.Expect(HttpMethod.Get, ProjectsUri).Respond(_ =>
            {
                entered.SetResult();
                return response.Task;
            });

            var first = this.service.OpenAsync(ServerAddress);
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
            var opening = this.service.State;
            var replacement = new Uri("http://localhost/replacement");
            Task<ErrorOr<IReadOnlyList<SysML2.NET.PSM.DTO.Project>>> second = null;

            if (dispose)
            {
                this.service.Dispose();
            }
            else
            {
                this.server.Expect(HttpMethod.Get, $"{replacement}/projects").Respond(JsonMediaType, "[]");
                second = this.service.OpenAsync(replacement);
            }

            response.SetException(new HttpRequestException("Late opening failure"));
            var retired = await first.WaitAsync(TimeSpan.FromSeconds(10));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(opening.Lifetime.IsCancellationRequested, Is.True);
                Assert.That(retired.FirstError.Code, Is.EqualTo(SessionErrors.ClosedCode));
            }

            if (dispose)
            {
                await this.service.DisposeAsync();
                Assert.That(this.service.State, Is.SameAs(SessionState.Disposed));
            }
            else
            {
                var reopened = await second.WaitAsync(TimeSpan.FromSeconds(10));
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(reopened.IsError, Is.False);
                    Assert.That(this.service.ServerAddress, Is.EqualTo(replacement));
                }
            }
        }

        [Test]
        public async Task VerifyThatARetiredCommandDoesNotHideAnApplicationDisposalFailure()
        {
            this.ExpectProjectPages();
            await this.service.OpenAsync(ServerAddress);
            var failure = new ObjectDisposedException("application resource");

            var result = await this.service.ExecuteAsync((_, _) =>
            {
                this.service.Close();
                throw failure;
            });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.FirstError.Code, Is.EqualTo(SessionErrors.FailedCode));
                Assert.That(result.FirstError.Metadata[SessionErrors.ExceptionKey], Is.SameAs(failure));
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task VerifyThatOnlyRetirementOfTheCommandTokenReportsClosed(bool linked)
        {
            this.ExpectProjectPages();
            await this.service.OpenAsync(ServerAddress);
            var lifetime = this.service.State.Lifetime;

            var result = await this.service.ExecuteAsync((_, token) =>
            {
                this.service.Close();
                throw new OperationCanceledException(linked ? token : lifetime);
            });

            Assert.That(result.FirstError.Code, Is.EqualTo(SessionErrors.ClosedCode));
        }

        private async Task VerifyDisconnectedAndReopenAsync()
        {
            var mutation = await this.service.MutateAsync<int>((_, _) => throw new AssertionException("Disconnected work ran."), new CancellationToken(true));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(this.service.State, Is.SameAs(SessionState.Closed));
                Assert.That(mutation.FirstError.Code, Is.EqualTo(SessionErrors.NotOpenCode));
            }

            this.ExpectProjectPages();
            var reopened = await this.service.OpenAsync(ServerAddress);
            Assert.That(reopened.IsError, Is.False);
        }


        private void VerifyWarning(Error error)
        {
            this.logger.Verify(x => x.Log(LogLevel.Warning, It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state.ToString().Contains(error.Code)),
                (Exception)error.Metadata[SessionErrors.ExceptionKey], It.IsAny<Func<It.IsAnyType, Exception, string>>()), Times.Once);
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
