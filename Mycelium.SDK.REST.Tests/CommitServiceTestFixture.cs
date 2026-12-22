// ------------------------------------------------------------------------------------------------
//  <copyright file="CommitServiceTestFixture.cs" company="Starion Group S.A.">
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
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;

    using ErrorOr;

    using Microsoft.Extensions.Logging;

    using Moq;

    using SysML2.NET.Core.DTO.Kernel.Packages;
    using SysML2.NET.PSM;
    using SysML2.NET.PSM.DTO;
    using SysML2.NET.REST.Exceptions;

    using SySML2.NET.REST;

    using ExternalData = SysML2.NET.PIM.DTO.ExternalData;

    [TestFixture]
    public class CommitServiceTestFixture
    {
        private static readonly Uri ServerAddress = new Uri("http://localhost/api");

        private static readonly TestCaseData[] RejectionCases =
        [
            new(HttpStatusCode.BadRequest, "Duplicate name"),
            new(HttpStatusCode.UnprocessableEntity, "Circular containment"),
            new(HttpStatusCode.Conflict, "Branch head changed"),
            new(HttpStatusCode.PreconditionFailed, "Stale revision")
        ];

        private static readonly TestCaseData[] FailureCases =
        [
            new("network", SessionErrors.UnavailableCode),
            new("server", SessionErrors.UnavailableCode),
            new("unauthorized", SessionErrors.UnavailableCode),
            new("notfound", SessionErrors.UnavailableCode),
            new("json", SessionErrors.UnavailableCode),
            new("timeout", SessionErrors.UnavailableCode),
            new("cancelled", SessionErrors.CancelledCode),
            new("unexpected", SessionErrors.FailedCode)
        ];

        private Mock<ISession> connection;

        private Mock<IPsmApiClient> client;

        private Mock<ILogger<SessionService>> logger;

        private SessionService session;

        private CommitService service;

        private Guid projectId;

        private Guid branchId;

        [SetUp]
        public void SetUp()
        {
            this.projectId = Guid.NewGuid();
            this.branchId = Guid.NewGuid();
            this.connection = new Mock<ISession>(MockBehavior.Strict);
            this.client = new Mock<IPsmApiClient>(MockBehavior.Strict);
            this.connection.SetupGet(connection => connection.Client).Returns(this.client.Object);
            this.connection.Setup(connection => connection.Open(ServerAddress, It.IsAny<CancellationToken>())).ReturnsAsync(new PagedResult<Project>());
            this.connection.Setup(connection => connection.Close());
            this.logger = new Mock<ILogger<SessionService>>();
            this.session = new SessionService(this.connection.Object, this.logger.Object);
            this.service = new CommitService(this.session);
        }

        [TearDown]
        public async Task TearDown()
        {
            await this.session.DisposeAsync();
        }

        [Test]
        public async Task VerifyThatOneRequestCarriesEachIdentityOnceAndTheCommitIsNotApplied()
        {
            await this.session.OpenAsync(ServerAddress);
            using var cancellation = new CancellationTokenSource();
            var updatedId = Guid.NewGuid();
            var deletedId = Guid.NewGuid();
            var createdId = Guid.NewGuid();
            var cancelledId = Guid.NewGuid();
            var restoredId = Guid.NewGuid();
            var changes = new ChangeSet([updatedId, deletedId, restoredId]);
            changes.Put(new ExternalData { Id = updatedId, ResourceIdentifier = "urn:old" });
            changes.Put(new ExternalData { Id = updatedId, ResourceIdentifier = "urn:updated" });
            changes.Put(new ExternalData { Id = deletedId });
            changes.Delete(deletedId);
            changes.Delete(deletedId);
            var created = new Package { Id = createdId, ElementId = createdId.ToString() };
            changes.Put(created);
            changes.Put(new ExternalData { Id = cancelledId });
            changes.Delete(cancelledId);
            changes.Delete(restoredId);
            changes.Put(new ExternalData { Id = restoredId, ResourceIdentifier = "urn:restored" });
            var expected = new Commit { Id = Guid.NewGuid() };
            CommitRequest received = null;
            this.client.Setup(client => client.PostCommitByProjectAsync(this.projectId, It.IsAny<CommitRequest>(), this.branchId, null, cancellation.Token))
                .Callback<Guid, CommitRequest, Guid?, PsmRequestOptions, CancellationToken>((_, request, _, _, _) => received = request).ReturnsAsync(expected);

            var result = await this.service.CommitAsync(this.projectId, this.branchId, changes, "Bulk edit", cancellation.Token);

            Assert.That(result.IsError, Is.False);
            Assert.That(received, Is.Not.Null);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Value, Is.SameAs(expected));
                Assert.That(received.Description, Is.EqualTo("Bulk edit"));
                Assert.That(received.Change, Has.Count.EqualTo(4), "Only the update, deletion, creation and restored payload should remain.");
                Assert.That(received.Change.Select(change => change.Identity.Id), Is.Unique, "Each identity must appear only once in the commit change set.");
                Assert.That(received.Change.Single(change => change.Identity.Id == deletedId).Payload, Is.Null);
                Assert.That(received.Change.Single(change => change.Identity.Id == updatedId).Payload,
                    Is.TypeOf<ExternalDataRequest>().With.Property(nameof(ExternalDataRequest.ResourceIdentifier)).EqualTo("urn:updated"));
                Assert.That(received.Change.Single(change => change.Identity.Id == restoredId).Payload,
                    Is.TypeOf<ExternalDataRequest>().With.Property(nameof(ExternalDataRequest.ResourceIdentifier)).EqualTo("urn:restored"));
                Assert.That(received.Change.Single(change => change.Identity.Id == createdId).Payload, Is.SameAs(created));
                Assert.That(changes.Count, Is.EqualTo(4));
                Assert.That(changes.IsEmpty, Is.False);
            }

            this.client.Verify(client => client.PostCommitByProjectAsync(this.projectId, It.IsAny<CommitRequest>(), this.branchId, null, cancellation.Token), Times.Once);
            this.client.VerifyNoOtherCalls();
            this.connection.Verify(connection => connection.Open(ServerAddress, It.IsAny<CancellationToken>()), Times.Once);
            this.connection.VerifyGet(connection => connection.Client, Times.AtLeastOnce);
            this.connection.VerifyNoOtherCalls();
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task VerifyThatMissingOrEmptyChangesAreRejectedWithoutExecuting(bool missing)
        {
            var sessionMock = new Mock<ISessionService>(MockBehavior.Strict);
            var commitService = new CommitService(sessionMock.Object);

            var result = await commitService.CommitAsync(this.projectId, this.branchId, missing ? null : new ChangeSet(), "Empty");

            Assert.That(result.FirstError.Code, Is.EqualTo(SessionErrors.InvalidChangeSetCode));
            sessionMock.VerifyNoOtherCalls();
        }

        [Test]
        public async Task VerifyThatSubmissionRequiresAnOpenSession()
        {
            var result = await this.service.CommitAsync(this.projectId, this.branchId, CreateChanges(), "Closed");

            Assert.That(result.FirstError.Code, Is.EqualTo(SessionErrors.NotOpenCode));
            this.client.VerifyNoOtherCalls();
        }

        [TestCaseSource(nameof(RejectionCases))]
        public async Task VerifyThatServerRejectionsArePreservedAndTheChangesCanBeRetried(HttpStatusCode status, string message)
        {
            await this.session.OpenAsync(ServerAddress);
            var changes = CreateChanges();
            var exception = new PsmApiException(status, new SysML2.NET.PSM.DTO.Error { Description = message });
            var expected = new Commit { Id = Guid.NewGuid() };
            CommitRequest rejectedRequest = null;
            CommitRequest retriedRequest = null;
            this.client.Setup(client => client.PostCommitByProjectAsync(this.projectId, It.IsAny<CommitRequest>(), this.branchId, null, It.IsAny<CancellationToken>()))
                .Callback<Guid, CommitRequest, Guid?, PsmRequestOptions, CancellationToken>((_, request, _, _, _) => rejectedRequest = request).ThrowsAsync(exception);

            var rejected = await this.service.CommitAsync(this.projectId, this.branchId, changes, "Edit");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(rejected.FirstError.Code, Is.EqualTo(SessionErrors.RejectedCode));
                Assert.That(rejected.FirstError.Description, Is.EqualTo(message));
                Assert.That(rejected.FirstError.Metadata[SessionErrors.ExceptionKey], Is.SameAs(exception));
                Assert.That(changes.Count, Is.EqualTo(1));
            }

            this.client.Setup(client => client.PostCommitByProjectAsync(this.projectId, It.IsAny<CommitRequest>(), this.branchId, null, It.IsAny<CancellationToken>()))
                .Callback<Guid, CommitRequest, Guid?, PsmRequestOptions, CancellationToken>((_, request, _, _, _) => retriedRequest = request).ReturnsAsync(expected);

            var retried = await this.service.CommitAsync(this.projectId, this.branchId, changes, "Edit");

            Assert.That(retried.IsError, Is.False);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(retried.Value, Is.SameAs(expected));
                Assert.That(retriedRequest, Is.Not.SameAs(rejectedRequest));
                Assert.That(retriedRequest.Change[0].Identity.Id, Is.EqualTo(rejectedRequest.Change[0].Identity.Id));
                Assert.That(retriedRequest.Change[0].Payload, Is.EqualTo(rejectedRequest.Change[0].Payload));
                Assert.That(changes.Count, Is.EqualTo(1));
            }

            this.client.Verify(client => client.PostCommitByProjectAsync(this.projectId, It.IsAny<CommitRequest>(), this.branchId, null, It.IsAny<CancellationToken>()), Times.Exactly(2));
        }

        [Test]
        public async Task VerifyThatAnUnstructuredRejectionMessageIsPreserved()
        {
            await this.session.OpenAsync(ServerAddress);
            var exception = new PsmApiException(HttpStatusCode.Conflict, null);
            this.client.Setup(client => client.PostCommitByProjectAsync(this.projectId, It.IsAny<CommitRequest>(), this.branchId, null, It.IsAny<CancellationToken>())).ThrowsAsync(exception);

            var result = await this.service.CommitAsync(this.projectId, this.branchId, CreateChanges(), "Edit");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.FirstError.Code, Is.EqualTo(SessionErrors.RejectedCode));
                Assert.That(result.FirstError.Description, Is.EqualTo(exception.Message));
            }
        }

        [TestCaseSource(nameof(FailureCases))]
        public async Task VerifyThatRequestFailuresKeepTheirExistingSessionCodes(string failure, string expectedCode)
        {
            await this.session.OpenAsync(ServerAddress);
            using var cancellation = new CancellationTokenSource();
            Exception exception = failure switch
            {
                "network" => new HttpRequestException("Unreachable"),
                "server" => new PsmApiException(HttpStatusCode.InternalServerError, new SysML2.NET.PSM.DTO.Error { Description = "Server failed" }),
                "unauthorized" => new PsmApiException(HttpStatusCode.Unauthorized, new SysML2.NET.PSM.DTO.Error { Description = "Sign in" }),
                "notfound" => new PsmApiException(HttpStatusCode.NotFound, new SysML2.NET.PSM.DTO.Error { Description = "Unknown project" }),
                "json" => new JsonException("Invalid response"),
                "timeout" or "cancelled" => new OperationCanceledException(cancellation.Token),
                _ => new InvalidOperationException("Unexpected failure")
            };

            var changes = CreateChanges();
            this.client.Setup(client => client.PostCommitByProjectAsync(this.projectId, It.IsAny<CommitRequest>(), this.branchId, null, cancellation.Token))
                .Callback<Guid, CommitRequest, Guid?, PsmRequestOptions, CancellationToken>((_, _, _, _, token) =>
                {
                    if (failure == "cancelled")
                    {
                        cancellation.Cancel();
                        Assert.That(token.IsCancellationRequested, Is.True);
                    }
                }).ThrowsAsync(exception);

            var result = await this.service.CommitAsync(this.projectId, this.branchId, changes, "Edit", cancellation.Token);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.FirstError.Code, Is.EqualTo(expectedCode));
                Assert.That(result.FirstError.Metadata[SessionErrors.ExceptionKey], Is.SameAs(exception));
                Assert.That(changes.Count, Is.EqualTo(1));
            }

            this.client.Verify(client => client.PostCommitByProjectAsync(this.projectId, It.IsAny<CommitRequest>(), this.branchId, null, cancellation.Token), Times.Once);
        }

        [Test]
        public async Task VerifyThatAnUnsupportedPayloadReturnsValidationWithoutExecutingTheSession()
        {
            var sessionMock = new Mock<ISessionService>(MockBehavior.Strict);
            var commitService = new CommitService(sessionMock.Object);
            var id = Guid.NewGuid();
            var payload = new SysML2.NET.Core.POCO.Kernel.Packages.Package { Id = id, ElementId = id.ToString() };
            var changes = new ChangeSet();
            changes.Put(payload);

            var result = await commitService.CommitAsync(this.projectId, this.branchId, changes, "Unsupported");

            Assert.That(result.IsError, Is.True);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.FirstError.Code, Is.EqualTo(SessionErrors.InvalidChangeSetCode));
                Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.Validation));
                Assert.That(result.FirstError.Description, Does.Contain(nameof(Package)));
                Assert.That(result.FirstError.Metadata[SessionErrors.ExceptionKey], Is.TypeOf<NotSupportedException>());
                Assert.That(changes.Count, Is.EqualTo(1));
            }

            sessionMock.VerifyNoOtherCalls();
        }

        [Test]
        public async Task VerifyThatRetiringDuringSubmissionPreservesTimeoutOrCallerCancellation([Values] bool reopen, [Values] bool cancelCaller)
        {
            await this.session.OpenAsync(ServerAddress);
            using var caller = new CancellationTokenSource();
            var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            this.logger.Setup(x => x.IsEnabled(LogLevel.Warning)).Returns(true);
            var response = new TaskCompletionSource<Commit>(TaskCreationOptions.RunContinuationsAsynchronously);
            this.client.Setup(client => client.PostCommitByProjectAsync(this.projectId, It.IsAny<CommitRequest>(), this.branchId, null, caller.Token))
                .Callback(() => entered.SetResult()).Returns(response.Task);

            var submitting = this.service.CommitAsync(this.projectId, this.branchId, CreateChanges(), "Edit", caller.Token);
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));

            if (reopen)
            {
                var replacement = await this.session.OpenAsync(ServerAddress);
                Assert.That(replacement.IsError, Is.False);
            }
            else
            {
                this.session.Close();
            }

            Assert.That(caller.IsCancellationRequested, Is.False);
            if (cancelCaller)
            {
                await caller.CancelAsync();
            }

            var failure = cancelCaller
                ? new TaskCanceledException("Caller cancelled", null, caller.Token)
                : new TaskCanceledException("POST timed out", new TimeoutException(), new CancellationToken(true));
            response.SetException(failure);
            var result = await submitting.WaitAsync(TimeSpan.FromSeconds(10));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.FirstError.Code, Is.EqualTo(cancelCaller ? SessionErrors.CancelledCode : SessionErrors.UnavailableCode));
                Assert.That(result.FirstError.Metadata?[SessionErrors.ExceptionKey], Is.SameAs(failure));
                this.logger.Verify(log => log.Log(LogLevel.Warning, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), failure,
                    It.IsAny<Func<It.IsAnyType, Exception, string>>()), cancelCaller ? Times.Never() : Times.Once());
                this.client.Verify(client => client.PostCommitByProjectAsync(this.projectId, It.IsAny<CommitRequest>(), this.branchId, null, caller.Token), Times.Once);
            }
        }


        [Test]
        public async Task VerifyThatAConfirmedCommitIsReturnedOnceEvenWhenTheConnectionClosesBeforeCompletion()
        {
            await this.session.OpenAsync(ServerAddress);
            var expected = new Commit { Id = Guid.NewGuid() };
            var changes = CreateChanges();
            this.client.Setup(client => client.PostCommitByProjectAsync(this.projectId, It.IsAny<CommitRequest>(), this.branchId, null, It.IsAny<CancellationToken>()))
                .Callback(this.session.Close).ReturnsAsync(expected);

            var result = await this.service.CommitAsync(this.projectId, this.branchId, changes, "Edit");

            Assert.That(result.IsError, Is.False, result.FirstError.Code);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Value, Is.SameAs(expected));
                Assert.That(this.session.ServerAddress, Is.Null);
                Assert.That(changes.Count, Is.EqualTo(1));
            }

            this.client.Verify(client => client.PostCommitByProjectAsync(this.projectId, It.IsAny<CommitRequest>(), this.branchId, null, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public async Task VerifyThatClosingDuringSubmissionPreservesAnExplicitRejectionWithoutRetrying()
        {
            await this.session.OpenAsync(ServerAddress);
            var rejection = new PsmApiException(HttpStatusCode.Conflict, new SysML2.NET.PSM.DTO.Error { Description = "Branch head changed" });
            this.client.Setup(client => client.PostCommitByProjectAsync(this.projectId, It.IsAny<CommitRequest>(), this.branchId, null, It.IsAny<CancellationToken>()))
                .Callback(this.session.Close).ThrowsAsync(rejection);

            var result = await this.service.CommitAsync(this.projectId, this.branchId, CreateChanges(), "Edit");

            Assert.That(result.IsError, Is.True);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.FirstError.Code, Is.EqualTo(SessionErrors.RejectedCode));
                Assert.That(result.FirstError.Metadata[SessionErrors.ExceptionKey], Is.SameAs(rejection));
                Assert.That(this.session.ServerAddress, Is.Null);
            }

            this.client.Verify(client => client.PostCommitByProjectAsync(this.projectId, It.IsAny<CommitRequest>(), this.branchId, null, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public async Task VerifyThatAMissingCommitResponseIsReportedAsUnavailable()
        {
            await this.session.OpenAsync(ServerAddress);
            this.client.Setup(client => client.PostCommitByProjectAsync(this.projectId, It.IsAny<CommitRequest>(), this.branchId, null, It.IsAny<CancellationToken>())).ReturnsAsync((Commit)null);

            var result = await this.service.CommitAsync(this.projectId, this.branchId, CreateChanges(), "Edit");

            Assert.That(result.FirstError.Code, Is.EqualTo(SessionErrors.UnavailableCode));
        }

        [Test]
        public void VerifyThatConstructionRequiresASession()
        {
            Assert.That(() => new CommitService(null), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("session"));
        }

        private static ChangeSet CreateChanges()
        {
            var id = Guid.NewGuid();
            var changes = new ChangeSet();
            changes.Put(new Package { Id = id, ElementId = id.ToString() });
            return changes;
        }
    }
}
