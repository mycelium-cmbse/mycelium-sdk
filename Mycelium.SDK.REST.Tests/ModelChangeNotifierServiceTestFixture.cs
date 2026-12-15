// ------------------------------------------------------------------------------------------------
//  <copyright file="ModelChangeNotifierServiceTestFixture.cs" company="Starion Group S.A.">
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
    using System.Reactive.Linq;
    using System.Runtime.CompilerServices;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;

    using ErrorOr;

    using Microsoft.Extensions.Logging.Abstractions;

    using Moq;

    using RichardSzalay.MockHttp;

    using SysML2.NET.Core.DTO.Root.Elements;
    using SysML2.NET.Dal;
    using SysML2.NET.Serializer.Json;

    using SySML2.NET.REST;

    using DataVersion = SysML2.NET.PIM.DTO.DataVersion;
    using Error = ErrorOr.Error;
    using PocoPackage = SysML2.NET.Core.POCO.Kernel.Packages.Package;

    [TestFixture]
    public sealed class ModelChangeNotifierServiceTestFixture
    {
        private static readonly Uri ServerAddress = new("http://localhost/api");

        private static readonly int[] ParentCounts = [0, 1, 2];

        private static readonly string[] InvalidDeltas = ["identity", "mismatch", "unsupported", "duplicate", "empty"];

        private MockHttpMessageHandler server;
        private Session native;
        private Assembler assembler;
        private SessionService service;
        private Guid projectId;
        private Guid branchId;
        private Guid head;

        private string ProjectUri => $"{ServerAddress}/projects/{this.projectId}";

        [SetUp]
        public async Task SetUp()
        {
            this.projectId = Guid.NewGuid();
            this.branchId = Guid.NewGuid();
            this.head = Guid.NewGuid();
            this.assembler = new Assembler();
            this.server = new MockHttpMessageHandler();
            this.server.When(HttpMethod.Get, $"{ServerAddress}/projects").Respond("application/json", "[]");
            await this.OpenAsync(this.assembler);
        }

        [TearDown]
        public async Task TearDown()
        {
            await this.service.DisposeAsync();
            this.server.VerifyNoOutstandingExpectation();
            this.server.Dispose();
        }

        private async Task OpenAsync(IAssembler target)
        {
            var factory = new Mock<IHttpClientFactory>(MockBehavior.Strict);
            factory.Setup(x => x.CreateClient(nameof(Session))).Returns(() => this.server.ToHttpClient());
            this.native = new Session(factory.Object, new DeSerializer(), new Serializer(), target);
            this.service = new SessionService(this.native, NullLogger<SessionService>.Instance);
            var opened = await this.service.OpenAsync(ServerAddress);
            Assert.That(opened.IsError, Is.False);
        }

        [Test]
        public async Task VerifyThatSubscribersSeeCanonicalUpdatesDeletionsAndTheAdvancedHeadExactlyOnce()
        {
            var id = Guid.NewGuid();
            var deletedId = Guid.NewGuid();
            await this.LoadBranchAsync(this.head, [Element(id, "Before"), Element(deletedId, "Delete")]);
            var original = this.assembler.Cache[id].Value;
            var branch = this.service.ActiveBranch;
            Assert.That(branch, Is.Not.Null);
            var first = this.Change();
            var second = this.Change(first.CommitId);
            this.Delta(first, [Version(id, Element(id, "After")), Version(deletedId, "null")]);
            this.Delta(second, []);
            var observed = new List<Guid>();

            using var subscription = this.service.Applied.Subscribe(change =>
            {
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(this.service.LocalHead, Is.EqualTo(change.CommitId));
                    Assert.That(this.native.CurrentCommit, Is.EqualTo(this.service.CurrentCommit));
                    Assert.That(this.native.CurrentBranch, Is.EqualTo(this.service.CurrentBranch));
                    Assert.That(this.service.CurrentCommit, Is.EqualTo((this.projectId, change.CommitId)));
                    Assert.That(this.assembler.Cache[id].Value, Is.SameAs(original));
                    Assert.That(((PocoPackage)original).DeclaredName, Is.EqualTo("After"));
                    Assert.That(this.assembler.Cache.ContainsKey(deletedId), Is.False);
                }

                observed.Add(change.CommitId);
            });

            var applied = await this.service.ApplyAsync(first);
            var duplicate = await this.service.ApplyAsync(first);
            var next = await this.service.ApplyAsync(second);
            var oldDuplicate = await this.service.ApplyAsync(first);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(applied.IsError, Is.False);
                Assert.That(duplicate.IsError, Is.False);
                Assert.That(next.IsError, Is.False);
                Assert.That(oldDuplicate.IsError, Is.False);
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(applied.Value, Is.EqualTo(ModelChangeApplication.Applied));
                Assert.That(duplicate.Value, Is.EqualTo(ModelChangeApplication.AlreadyApplied));
                Assert.That(next.Value, Is.EqualTo(ModelChangeApplication.Applied));
                Assert.That(oldDuplicate.Value, Is.EqualTo(ModelChangeApplication.AlreadyApplied));
                Assert.That(observed, Is.EqualTo<Guid[]>([first.CommitId, second.CommitId]), "Only successfully applied commits are emitted, in order.");
                Assert.That(this.service.ActiveBranch, Is.SameAs(branch), "Advancing a head must not replace the workspace target.");
                Assert.That(branch.ProjectId, Is.EqualTo(this.projectId));
                Assert.That(branch.BranchId, Is.EqualTo(this.branchId));
                Assert.That(this.server.GetMatchCount(this.server.Fallback), Is.Zero);
            }
        }

        [TestCaseSource(nameof(ParentCounts))]
        public async Task VerifyThatMissingOrAmbiguousParentsRequireCatchUpWithoutRetrievalOrMutation(int parentCount)
        {
            await this.LoadBranchAsync(this.head);
            Guid[] parents = parentCount switch { 0 => [], 1 => [Guid.NewGuid()], _ => [this.head, Guid.NewGuid()] };
            var change = new ModelChangeNotification(this.projectId, this.branchId, Guid.NewGuid(), parents);
            var emissions = 0;
            using var subscription = this.service.Applied.Subscribe(_ => emissions++);

            var result = await this.service.ApplyAsync(change);

            Assert.That(result.IsError, Is.False);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Value, Is.EqualTo(ModelChangeApplication.CatchUpRequired));
                Assert.That(this.service.LocalHead, Is.EqualTo(this.head));
                Assert.That(emissions, Is.Zero);
                Assert.That(this.server.GetMatchCount(this.server.Fallback), Is.Zero);
            }
        }

        [Test]
        public async Task VerifyThatAnEmptyBranchAcceptsItsInitialCommitAndDetachedLoadingClearsTheTarget()
        {
            await this.LoadBranchAsync(null);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(this.service.CurrentBranch, Is.EqualTo((this.projectId, this.branchId)));
                Assert.That(this.service.LocalHead, Is.Null);
            }

            var change = new ModelChangeNotification(this.projectId, this.branchId, Guid.NewGuid(), []);
            this.Delta(change, []);
            var result = await this.service.ApplyAsync(change);
            Assert.That(result.IsError, Is.False);
            var id = Guid.NewGuid();
            this.server.Expect(HttpMethod.Get, $"{this.ProjectUri}/commits/{this.head}/diff")
                .WithQueryString("baseCommitId", change.CommitId.ToString()).Respond(HttpStatusCode.NotImplemented);
            this.Elements(this.head, [Element(id, "Historical")]);

            await this.service.LoadCommit(this.projectId, this.head, CancellationToken.None);
            var detached = await this.service.ApplyAsync(this.Change());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Value, Is.EqualTo(ModelChangeApplication.Applied));
                Assert.That(this.service.ActiveBranch, Is.Null);
                Assert.That(this.service.LocalHead, Is.EqualTo(this.head));
                Assert.That(detached.FirstError.Code, Is.EqualTo("Model.Scope"));
                Assert.That(this.assembler.Cache.ContainsKey(id), Is.True);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task VerifyThatNotificationsForAnotherProjectOrBranchDoNotRetrieveDeltas(bool otherProject)
        {
            await this.LoadBranchAsync(this.head);
            var change = new ModelChangeNotification(otherProject ? Guid.NewGuid() : this.projectId, otherProject ? this.branchId : Guid.NewGuid(), Guid.NewGuid(), [this.head]);

            var result = await this.service.ApplyAsync(change);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.FirstError.Code, Is.EqualTo("Model.Scope"));
                Assert.That(this.server.GetMatchCount(this.server.Fallback), Is.Zero);
                Assert.That(this.service.CurrentCommit, Is.EqualTo(this.native.CurrentCommit));
            }
        }

        [Test]
        public async Task VerifyThatReloadingTheOriginalHeadUsesTheNativeDiffFromTheAppliedCommit()
        {
            var id = Guid.NewGuid();
            await this.LoadBranchAsync(this.head, [Element(id, "Initial")]);
            var change = this.Change();
            this.Delta(change, [Version(id, Element(id, "Changed"))]);
            var applied = await this.service.ApplyAsync(change);
            Assert.That(applied.Value, Is.EqualTo(ModelChangeApplication.Applied));

            this.ExpectBranch(this.head);
            var version = Version(id, Element(id, "Initial"));
            this.server.Expect(HttpMethod.Get, $"{this.ProjectUri}/commits/{this.head}/diff").WithQueryString("baseCommitId", change.CommitId.ToString())
                .Respond("application/json", $$"""[{"@type":"DataDifference","compareData":{{version}} }]""");
            await this.service.LoadBranchHead(this.projectId, this.branchId, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(((PocoPackage)this.assembler.Cache[id].Value).DeclaredName, Is.EqualTo("Initial"));
                Assert.That(this.service.LocalHead, Is.EqualTo(this.head));
            }
        }

        [Test]
        public async Task VerifyThatFailedLaterPagesLeaveTheModelAndHeadUnchangedAndCanBeRetried()
        {
            var id = Guid.NewGuid();
            await this.LoadBranchAsync(this.head, [Element(id, "Before")]);
            var change = this.Change();
            var uri = this.ChangesUri(change);
            var link = new KeyValuePair<string, string>("Link", $"<{uri}?page%5Bafter%5D=next>; rel=\"next\"");
            var firstPage = $"[{Version(id, Element(id, "After"))}]";
            this.server.Expect(HttpMethod.Get, uri).WithExactQueryString("").Respond(HttpStatusCode.OK, [link], "application/json", firstPage);
            this.server.Expect(HttpMethod.Get, uri).WithQueryString("page[after]", "next").Throw(new HttpRequestException("Offline"));

            var failed = await this.service.ApplyAsync(change);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(failed.FirstError.Code, Is.EqualTo(SessionErrors.UnavailableCode), failed.FirstError.Metadata?[SessionErrors.ExceptionKey]?.ToString());
                Assert.That(this.service.LocalHead, Is.EqualTo(this.head));
                Assert.That(((PocoPackage)this.assembler.Cache[id].Value).DeclaredName, Is.EqualTo("Before"));
            }

            this.server.Expect(HttpMethod.Get, uri).WithExactQueryString("").Respond(HttpStatusCode.OK, [link], "application/json", firstPage);
            this.server.Expect(HttpMethod.Get, uri).WithQueryString("page[after]", "next").Respond("application/json", "[]");
            var retried = await this.service.ApplyAsync(change);

            Assert.That(retried.IsError, Is.False);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(retried.Value, Is.EqualTo(ModelChangeApplication.Applied));
                Assert.That(((PocoPackage)this.assembler.Cache[id].Value).DeclaredName, Is.EqualTo("After"));
            }
        }

        [TestCaseSource(nameof(InvalidDeltas))]
        public async Task VerifyThatInvalidDeltasAreRejectedBeforeAnyGraphMutation(string failure)
        {
            var id = Guid.NewGuid();
            await this.LoadBranchAsync(this.head, [Element(id, "Before")]);
            var change = this.Change();
            var otherId = Guid.NewGuid();
            var invalid = failure switch
            {
                "identity" => """{"@type":"DataVersion","identity":null,"payload":null}""",
                "mismatch" => Version(otherId, Element(id, "Wrong")),
                "unsupported" => Version(otherId, $$"""{"@type":"ExternalData","@id":"{{otherId}}","resourceIdentifier":"urn:example:resource"}"""),
                "duplicate" => Version(id, Element(id, "Duplicate")),
                _ => Version(Guid.Empty, "null")
            };
            this.Delta(change, [Version(id, Element(id, "After")), invalid]);
            var emissions = 0;
            using var subscription = this.service.Applied.Subscribe(_ => emissions++);

            var result = await this.service.ApplyAsync(change);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.FirstError.Code, Is.EqualTo("Model.InvalidDelta"));
                Assert.That(emissions, Is.Zero);
                Assert.That(this.native.CurrentCommit, Is.EqualTo(this.service.CurrentCommit));
                Assert.That(this.service.LocalHead, Is.EqualTo(this.head));
                Assert.That(((PocoPackage)this.assembler.Cache[id].Value).DeclaredName, Is.EqualTo("Before"));
            }
        }

        [Test]
        public async Task VerifyThatANullWireRecordFailsBeforeAssemblyAndLeavesTheRevisionAvailableForRetry()
        {
            await this.LoadBranchAsync(this.head);
            var change = this.Change();
            var id = Guid.NewGuid();
            this.Delta(change, [Version(id, Element(id, "Partial")), "null"]);
            var emissions = 0;
            using var subscription = this.service.Applied.Subscribe(_ => emissions++);

            var failed = await this.service.ApplyAsync(change);

            Assert.That(failed.IsError, Is.True);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(failed.FirstError.Code, Is.EqualTo(SessionErrors.FailedCode));
                Assert.That(failed.FirstError.Metadata[SessionErrors.ExceptionKey], Is.TypeOf<InvalidOperationException>());
                Assert.That(this.assembler.Cache, Is.Empty);
                Assert.That(this.service.LocalHead, Is.EqualTo(this.head));
                Assert.That(this.service.CurrentCommit, Is.EqualTo(this.native.CurrentCommit));
                Assert.That(emissions, Is.Zero);
            }

            this.Delta(change, []);
            var retried = await this.service.ApplyAsync(change);
            Assert.That(retried.Value, Is.EqualTo(ModelChangeApplication.Applied));
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task VerifyThatClosingOrReplacingTheConnectionRunsAfterAnAdmittedDelta(bool reconnect)
        {
            await this.LoadBranchAsync(this.head);
            var change = this.Change();
            var completion = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
            this.server.Expect(HttpMethod.Get, this.ChangesUri(change)).Respond(_ => completion.Task);
            var emissions = 0;
            using var subscription = this.service.Applied.Subscribe(_ => emissions++);
            var applying = this.service.ApplyAsync(change);
            var closing = this.service.CloseAsync();
            var reopening = reconnect ? this.service.OpenAsync(ServerAddress) : null;
            Assert.That(this.service.LocalHead, Is.EqualTo(this.head));
            completion.SetResult(JsonResponse("[]"));
            var result = await applying;
            await closing;

            if (reopening != null)
            {
                var reopened = await reopening;
                Assert.That(reopened.IsError, Is.False);
            }

            Assert.That(result.IsError, Is.False);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Value, Is.EqualTo(ModelChangeApplication.Applied));
                Assert.That(this.service.LocalHead, Is.Null);
                Assert.That(this.service.ActiveBranch, Is.Null);
                Assert.That(emissions, Is.EqualTo(1));
                Assert.That(this.assembler.Cache, Is.Empty);
            }
        }

        [Test]
        public async Task VerifyThatConcurrentSuccessorsAreSerializedAndSubscribersCanUnsubscribe()
        {
            await this.LoadBranchAsync(this.head);
            var first = this.Change();
            var second = this.Change(first.CommitId);
            var completion = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
            this.server.Expect(HttpMethod.Get, this.ChangesUri(first)).Respond(_ => completion.Task);
            var nextRequest = this.Delta(second, []);
            var observed = new List<Guid>();
            using (this.service.Applied.Subscribe(change => observed.Add(change.CommitId)))
            {
                var applyingFirst = this.service.ApplyAsync(first);
                var applyingSecond = this.service.ApplyAsync(second);
                Assert.That(this.server.GetMatchCount(nextRequest), Is.Zero);
                completion.SetResult(JsonResponse("[]"));
                await applyingFirst;
                await applyingSecond;
            }

            var third = this.Change(second.CommitId);
            this.Delta(third, []);
            await this.service.ApplyAsync(third);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(observed, Is.EqualTo<Guid[]>([first.CommitId, second.CommitId]), "Subscribers see commits in application order until disposal.");
                Assert.That(this.service.LocalHead, Is.EqualTo(third.CommitId));
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task VerifyThatCancellationBeforeAdmissionOrAfterRetrievalDoesNotAdvanceTheHead(bool afterRetrieval)
        {
            await this.LoadBranchAsync(this.head);
            var change = this.Change();
            using var cancellation = new CancellationTokenSource();

            if (afterRetrieval)
            {
                this.server.Expect(HttpMethod.Get, this.ChangesUri(change)).Respond(_ =>
                {
                    cancellation.Cancel();
                    return JsonResponse("[]");
                });
            }
            else
            {
                await cancellation.CancelAsync();
            }

            var result = await this.service.ApplyAsync(change, cancellation.Token);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.FirstError.Code, Is.EqualTo(SessionErrors.CancelledCode));
                Assert.That(this.service.LocalHead, Is.EqualTo(this.head));
            }
        }

        [Test]
        public async Task VerifyThatCompletedApplicationDoesNotRetainTheTransientDto()
        {
            var reference = await this.ApplyTransientPayloadAsync();

            // Collection distinguishes collectible transport data from payloads retained by the SDK.
            GC.Collect();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(reference.IsAlive, Is.False, "Neither the completed operation nor the notifier may retain a DTO.");
                Assert.That(this.assembler.Cache, Has.Count.EqualTo(1));
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private async Task<WeakReference> ApplyTransientPayloadAsync()
        {
            var target = await this.OpenWithObservedAssemblerAsync();
            WeakReference reference = null;
            target.Setup(x => x.Synchronize(It.IsAny<IEnumerable<DataVersion>>())).Callback<IEnumerable<DataVersion>>(versions =>
            {
                var batch = versions.ToList();
                reference = new WeakReference(batch.Single().Payload);
                this.assembler.Synchronize(batch);
            });

            var change = this.Change();
            var id = Guid.NewGuid();
            this.Delta(change, [Version(id, Element(id, "Transient"))]);
            var result = await this.service.ApplyAsync(change);
            Assert.That(result.IsError, Is.False);
            target.Invocations.Clear();
            return reference;
        }

        [Test]
        public async Task VerifyThatReentrantClosureWaitsUntilCurrentObserversHaveReadTheRevision()
        {
            await this.LoadBranchAsync(this.head);
            var change = this.Change();
            this.Delta(change, []);
            var laterEmissions = 0;
            using var closing = this.service.Applied.Subscribe(_ => this.service.Close());
            using var later = this.service.Applied.Subscribe(notification =>
            {
                Assert.That(this.service.LocalHead, Is.EqualTo(notification.CommitId));
                laterEmissions++;
            });

            var result = await this.service.ApplyAsync(change);
            await this.service.CloseAsync();

            Assert.That(result.IsError, Is.False);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.Value, Is.EqualTo(ModelChangeApplication.Applied));
                Assert.That(laterEmissions, Is.EqualTo(1));
                Assert.That(this.service.LocalHead, Is.Null);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task VerifyThatInterruptedAssemblyInvalidatesBothRevisionsWithoutPublishing(bool notification)
        {
            var failing = await this.OpenWithObservedAssemblerAsync();
            failing.Setup(x => x.Synchronize(It.IsAny<IEnumerable<DataVersion>>())).Callback<IEnumerable<DataVersion>>(versions =>
            {
                this.assembler.Synchronize(versions);
                throw new InvalidOperationException("Assembly interrupted");
            });

            var change = this.Change();
            var id = Guid.NewGuid();
            var version = Version(id, Element(id, "Partial"));
            var emissions = 0;
            using var subscription = this.service.Applied.Subscribe(_ => emissions++);
            Error error;

            if (notification)
            {
                this.Delta(change, [version]);
                error = (await this.service.ApplyAsync(change)).FirstError;
            }
            else
            {
                this.server.Expect(HttpMethod.Get, $"{this.ProjectUri}/commits/{change.CommitId}/diff")
                    .Respond("application/json", $$"""[{"@type":"DataDifference","compareData":{{version}} }]""");
                error = (await this.service.ExecuteAsync((context, token) => context.LoadCommit(this.projectId, change.CommitId, token))).FirstError;
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(error.Code, Is.EqualTo(SessionErrors.FailedCode));
                Assert.That(this.assembler.Cache.ContainsKey(id), Is.True);
                Assert.That(this.native.CurrentCommit, Is.Null);
                Assert.That(this.native.CurrentBranch, Is.Null);
                Assert.That(this.service.CurrentCommit, Is.Null);
                Assert.That(this.service.ActiveBranch, Is.Null);
                Assert.That(this.service.LocalHead, Is.Null);
                Assert.That(this.service.Client, Is.SameAs(this.native.Client));
                Assert.That(emissions, Is.Zero);
            }
        }

        [Test]
        public async Task VerifyThatModelLoadPagingFailuresKeepTheirOriginalSessionClassification()
        {
            await this.LoadBranchAsync(this.head);
            var otherCommit = Guid.NewGuid();
            this.server.When(HttpMethod.Get, $"{this.ProjectUri}/commits/{otherCommit}/diff").Respond(HttpStatusCode.NotImplemented);
            this.server.When(HttpMethod.Get, $"{this.ProjectUri}/commits/{otherCommit}/elements").Throw(new HttpRequestException("Offline"));

            var result = await this.service.ExecuteAsync((context, token) => context.LoadCommit(this.projectId, otherCommit, token));

            await Assert.ThatAsync(() => this.service.LoadCommit(this.projectId, otherCommit, CancellationToken.None), Throws.TypeOf<HttpRequestException>());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.FirstError.Code, Is.EqualTo(SessionErrors.UnavailableCode));
                Assert.That(this.service.LocalHead, Is.EqualTo(this.head));
            }
        }

        [Test]
        public async Task VerifyThatClosingRunsAfterAdmittedModelLoadingWithoutRestoringARetiredGraph()
        {
            await this.LoadBranchAsync(this.head);
            var otherCommit = Guid.NewGuid();
            var completion = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
            this.server.Expect(HttpMethod.Get, $"{this.ProjectUri}/commits/{otherCommit}/diff").Respond(HttpStatusCode.NotImplemented);
            this.server.Expect(HttpMethod.Get, $"{this.ProjectUri}/commits/{otherCommit}/elements").Respond(_ => completion.Task);
            var loading = this.service.ExecuteAsync((context, token) => context.LoadCommit(this.projectId, otherCommit, token));
            var closing = this.service.CloseAsync();
            Assert.That(this.service.CurrentCommit, Is.EqualTo((this.projectId, this.head)));
            completion.SetResult(JsonResponse($"[{Element(Guid.NewGuid(), "Retired")}]"));
            var result = await loading;
            await closing;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.IsError, Is.False);
                Assert.That(this.service.CurrentCommit, Is.Null);
                Assert.That(this.service.ActiveBranch, Is.Null);
                Assert.That(this.assembler.Cache, Is.Empty, "Closure follows the queued load and clears the completed graph.");
            }
        }

        [Test]
        public async Task VerifyThatFailedModelReplacementInvalidatesTheSessionRevision()
        {
            var otherCommit = Guid.NewGuid();
            var failing = await this.OpenWithObservedAssemblerAsync();
            this.server.Expect(HttpMethod.Get, $"{this.ProjectUri}/commits/{otherCommit}/diff").Respond(HttpStatusCode.NotImplemented);
            this.Elements(otherCommit, [Element(Guid.NewGuid(), "Replacement")]);
            failing.Setup(assembler => assembler.Synchronize(It.Is<IEnumerable<IElement>>(elements => elements.Any()), It.IsAny<IEnumerable<Guid>>()))
                .Throws(new InvalidOperationException("Assembly interrupted"));

            var result = await this.service.ExecuteAsync((context, token) => context.LoadCommit(this.projectId, otherCommit, token));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.FirstError.Code, Is.EqualTo(SessionErrors.FailedCode));
                Assert.That(this.service.CurrentCommit, Is.Null);
                Assert.That(this.service.ActiveBranch, Is.Null);
            }
        }

        [Test]
        public async Task VerifyThatConstructorAndNotificationGuardsDoNotFabricateSuccess()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => new ModelChangeNotification(this.projectId, this.branchId, this.head, null), Throws.ArgumentNullException);
                Assert.That(() => new ModelChangeNotification(Guid.Empty, this.branchId, this.head, []), Throws.ArgumentException);
                Assert.That(() => new ModelChangeNotification(this.projectId, Guid.Empty, this.head, []), Throws.ArgumentException);
                Assert.That(() => new ModelChangeNotification(this.projectId, this.branchId, Guid.Empty, []), Throws.ArgumentException);
                Assert.That(() => new ModelChangeNotification(this.projectId, this.branchId, this.head, [Guid.Empty]), Throws.ArgumentException);
            }

            await Assert.ThatAsync(() => this.service.ApplyAsync(null), Throws.ArgumentNullException);
            await Assert.ThatAsync(() => this.service.ApplyCommit(this.projectId, this.branchId, this.head, null, CancellationToken.None), Throws.ArgumentNullException);
            await Assert.ThatAsync(() => this.service.ApplyCommit(this.projectId, this.branchId, this.head, [Guid.Empty], CancellationToken.None), Throws.ArgumentException);
            await Assert.ThatAsync(() => this.service.LoadBranchHead(Guid.Empty, this.branchId, CancellationToken.None), Throws.ArgumentException);
            await Assert.ThatAsync(() => this.service.LoadBranchHead(this.projectId, Guid.Empty, CancellationToken.None), Throws.ArgumentException);
            await Assert.ThatAsync(() => this.service.LoadCommit(Guid.Empty, this.head, CancellationToken.None), Throws.ArgumentException);
            await Assert.ThatAsync(() => this.service.LoadCommit(this.projectId, Guid.Empty, CancellationToken.None), Throws.ArgumentException);

            await this.service.CloseAsync();
            await Assert.ThatAsync(() => this.service.ApplyCommit(this.projectId, this.branchId, this.head, [], CancellationToken.None), Throws.InvalidOperationException);
            await Assert.ThatAsync(() => this.service.LoadBranchHead(this.projectId, this.branchId, CancellationToken.None), Throws.InvalidOperationException);
            await Assert.ThatAsync(() => this.service.LoadCommit(this.projectId, this.head, CancellationToken.None), Throws.InvalidOperationException);
        }

        [Test]
        public async Task VerifyThatAnUnloadedOrDisconnectedSessionCannotApplyAndParentDataIsImmutable()
        {
            Guid[] parents = [this.head];
            var change = new ModelChangeNotification(this.projectId, this.branchId, Guid.NewGuid(), parents);
            parents[0] = Guid.NewGuid();
            var unloaded = await this.service.ApplyAsync(change);
            await this.service.CloseAsync();
            var disconnected = await this.service.ApplyAsync(change);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(change.Parents[0], Is.EqualTo(this.head));
                Assert.That(unloaded.FirstError.Code, Is.EqualTo("Model.Scope"));
                Assert.That(disconnected.FirstError.Code, Is.EqualTo(SessionErrors.NotOpenCode));
            }
        }

        [Test]
        public async Task VerifyThatObserversCanReadFromAnotherThreadAndQueueTheNextNotification()
        {
            await this.LoadBranchAsync(this.head);
            var first = this.Change();
            var second = this.Change(first.CommitId);
            this.Delta(first, []);
            this.Delta(second, []);
            var next = new TaskCompletionSource<Task<ErrorOr<ModelChangeApplication>>>(TaskCreationOptions.RunContinuationsAsynchronously);
            var observed = new List<Guid>();
            using var subscription = this.service.Applied.Subscribe(change =>
            {
                var state = Task.Run(() => (this.service.LocalHead, this.service.ActiveBranch, this.service.CurrentCommit))
                    .WaitAsync(TimeSpan.FromSeconds(10)).GetAwaiter().GetResult();

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(state.LocalHead, Is.EqualTo(change.CommitId));
                    Assert.That(state.ActiveBranch.ProjectId, Is.EqualTo(this.projectId));
                    Assert.That(state.CurrentCommit, Is.EqualTo((this.projectId, change.CommitId)));
                }

                observed.Add(change.CommitId);

                if (change.CommitId == first.CommitId)
                {
                    next.TrySetResult(this.service.ApplyAsync(second));
                }
            });

            var firstResult = await this.service.ApplyAsync(first).WaitAsync(TimeSpan.FromSeconds(10));
            Assert.That(firstResult.IsError, Is.False);
            var following = await next.Task.WaitAsync(TimeSpan.FromSeconds(10));
            var secondResult = await following.WaitAsync(TimeSpan.FromSeconds(10));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(secondResult.IsError, Is.False);
                Assert.That(observed, Is.EqualTo<Guid[]>([first.CommitId, second.CommitId]), "Reentrant notifications are processed after current publication.");
                Assert.That(this.service.LocalHead, Is.EqualTo(second.CommitId));
            }
        }

        [Test]
        public async Task VerifyThatAnObserverFailureDoesNotPoisonTheQueueOrRepeatAnAppliedCommit()
        {
            await this.LoadBranchAsync(this.head);
            var first = this.Change();
            var second = this.Change(first.CommitId);
            this.Delta(first, []);
            this.Delta(second, []);
            ErrorOr<ModelChangeApplication> failed;

            using (this.service.Applied.Subscribe(_ => throw new InvalidOperationException("Observer failed")))
            {
                failed = await this.service.ApplyAsync(first);
            }

            Assert.That(failed.FirstError.Code, Is.EqualTo(SessionErrors.FailedCode));
            var duplicate = await this.service.ApplyAsync(first);
            var following = await this.service.ApplyAsync(second);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(duplicate.IsError, Is.False);
                Assert.That(duplicate.Value, Is.EqualTo(ModelChangeApplication.AlreadyApplied));
                Assert.That(following.IsError, Is.False);
                Assert.That(this.service.LocalHead, Is.EqualTo(second.CommitId));
            }
        }

        [Test]
        public async Task VerifyThatConcurrentDisposalRejectsPendingWorkAndClosesAfterTheActiveOperation()
        {
            var target = await this.OpenWithObservedAssemblerAsync();
            target.Setup(x => x.Synchronize(It.IsAny<IEnumerable<DataVersion>>()));
            var first = this.Change();
            var second = this.Change(first.CommitId);
            var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var response = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
            this.server.Expect(HttpMethod.Get, this.ChangesUri(first)).Respond(_ =>
            {
                entered.TrySetResult();
                return response.Task;
            });
            var emissions = 0;
            using var subscription = this.service.Applied.Subscribe(_ => emissions++);
            var active = this.service.ApplyAsync(first);
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
            var pending = this.service.ApplyAsync(second);
            await Task.WhenAll(Task.Run(this.service.Dispose), Task.Run(this.service.Dispose)).WaitAsync(TimeSpan.FromSeconds(10));
            var rejected = await this.service.GetProjectsAsync();
            response.SetResult(JsonResponse("[]"));
            var applied = await active.WaitAsync(TimeSpan.FromSeconds(10));
            var skipped = await pending.WaitAsync(TimeSpan.FromSeconds(10));
            await this.service.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(applied.IsError, Is.False);
                Assert.That(skipped.FirstError.Metadata[SessionErrors.ExceptionKey], Is.TypeOf<ObjectDisposedException>());
                Assert.That(rejected.FirstError.Metadata[SessionErrors.ExceptionKey], Is.TypeOf<ObjectDisposedException>());
                Assert.That(emissions, Is.Zero);
                Assert.That(this.service.LocalHead, Is.Null);
                Assert.That(this.service.ServerAddress, Is.Null);
                Assert.That(this.server.GetMatchCount(this.server.Fallback), Is.Zero);
            }

            target.Verify(x => x.Synchronize(It.IsAny<IEnumerable<IElement>>(), It.IsAny<IEnumerable<Guid>>()), Times.Once);
        }

        [Test]
        public async Task VerifyThatCancelledModelLoadingPreservesThePublishedRevisionAndFollowingWorkContinues()
        {
            await this.LoadBranchAsync(this.head);
            var branch = this.service.ActiveBranch;
            var otherCommit = Guid.NewGuid();
            using var cancellation = new CancellationTokenSource();
            this.server.Expect(HttpMethod.Get, $"{this.ProjectUri}/commits/{otherCommit}/diff").Respond(async _ =>
            {
                await cancellation.CancelAsync();
                return JsonResponse("[]");
            });

            var result = await this.service.ExecuteAsync((context, token) => context.LoadCommit(this.projectId, otherCommit, token), cancellation.Token);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.FirstError.Code, Is.EqualTo(SessionErrors.CancelledCode));
                Assert.That(this.service.LocalHead, Is.EqualTo(this.head));
                Assert.That(this.service.ActiveBranch, Is.SameAs(branch));
            }

            var following = this.Change();
            this.Delta(following, []);
            var applied = await this.service.ApplyAsync(following);
            Assert.That(applied.IsError, Is.False);
            Assert.That(this.service.LocalHead, Is.EqualTo(following.CommitId));
        }

        [Test]
        public async Task VerifyThatASupersededReadPublishesTheNativeRevisionWithoutEmitting()
        {
            await this.LoadBranchAsync(this.head);
            var change = this.Change();
            var emissions = 0;
            using var subscription = this.service.Applied.Subscribe(_ => emissions++);
            this.server.Expect(HttpMethod.Get, this.ChangesUri(change)).Respond(async _ =>
            {
                await this.native.LoadCommit(this.projectId, this.head, CancellationToken.None);
                return JsonResponse("[]");
            });

            var result = await this.service.ApplyAsync(change);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.FirstError.Code, Is.EqualTo("Model.Stale"));
                Assert.That(this.service.CurrentBranch, Is.Null);
                Assert.That(this.service.CurrentCommit, Is.EqualTo(this.native.CurrentCommit));
                Assert.That(this.service.LocalHead, Is.EqualTo(this.head));
                Assert.That(emissions, Is.Zero);
            }
        }

        [Test]
        public async Task VerifyThatNativeContextReturnsStaleWhenTheConnectionIsRetiredDuringRetrieval()
        {
            await this.LoadBranchAsync(this.head);
            var change = this.Change();
            this.server.Expect(HttpMethod.Get, this.ChangesUri(change)).Respond(_ =>
            {
                this.native.Close();
                return JsonResponse("[]");
            });

            var result = await this.service.ApplyCommit(change.ProjectId, change.BranchId, change.CommitId, change.Parents, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.EqualTo(CommitApplication.Stale));
                Assert.That(this.service.CurrentCommit, Is.Null);
                Assert.That(this.service.CurrentBranch, Is.Null);
                Assert.That(this.service.ServerAddress, Is.Null);
                Assert.That(this.service.Client, Is.Null);
            }
        }

        [Test]
        public async Task VerifyThatNativeContextApplicationQueuesBehindNotificationsAndPublishesTheNativeHead()
        {
            await this.LoadBranchAsync(this.head);
            var first = this.Change();
            var next = this.Change(first.CommitId);
            var completion = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
            this.server.Expect(HttpMethod.Get, this.ChangesUri(first)).Respond(_ => completion.Task);
            var request = this.Delta(next, []);
            var observed = new List<ModelChangeNotification>();
            using var subscription = this.service.Applied.Subscribe(observed.Add);
            var applying = this.service.ApplyAsync(first);
            Guid[] parents = [first.CommitId];
            var queued = this.service.ApplyCommit(this.projectId, this.branchId, next.CommitId, parents, CancellationToken.None);
            parents[0] = Guid.NewGuid();
            Assert.That(this.server.GetMatchCount(request), Is.Zero);
            completion.SetResult(JsonResponse("[]"));
            var applied = await applying;
            var result = await queued;
            var duplicate = await this.service.ApplyAsync(next);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(applied.Value, Is.EqualTo(ModelChangeApplication.Applied));
                Assert.That(result, Is.EqualTo(CommitApplication.Applied));
                Assert.That(duplicate.Value, Is.EqualTo(ModelChangeApplication.AlreadyApplied));
                Assert.That(this.service.CurrentCommit, Is.EqualTo(this.native.CurrentCommit));
                Assert.That(this.service.LocalHead, Is.EqualTo(next.CommitId));
                Assert.That(this.service.CurrentBranch, Is.EqualTo(this.native.CurrentBranch));
                Assert.That(observed, Is.EqualTo<ModelChangeNotification[]>([first]), "Only transport notifications are emitted.");
                Assert.That(this.server.GetMatchCount(request), Is.EqualTo(1));
            }
        }

        private async Task<Mock<IAssembler>> OpenWithObservedAssemblerAsync()
        {
            await this.service.DisposeAsync();
            var target = new Mock<IAssembler>(MockBehavior.Strict);
            target.SetupGet(x => x.Cache).Returns(this.assembler.Cache);
            target.Setup(x => x.Synchronize(It.IsAny<IEnumerable<IElement>>(), It.IsAny<IEnumerable<Guid>>()))
                .Callback<IEnumerable<IElement>, IEnumerable<Guid>>(this.assembler.Synchronize);
            await this.OpenAsync(target.Object);
            await this.LoadBranchAsync(this.head);
            target.Invocations.Clear();
            return target;
        }

        private async Task LoadBranchAsync(Guid? commit, IReadOnlyList<string> elements = null)
        {
            this.ExpectBranch(commit);

            if (commit is { } id)
            {
                this.Elements(id, elements ?? []);
            }

            var loaded = await this.service.ExecuteAsync((context, token) => context.LoadBranchHead(this.projectId, this.branchId, token));
            Assert.That(loaded.IsError, Is.False, loaded.IsError ? loaded.FirstError.Description : "Branch loaded.");
        }

        private void ExpectBranch(Guid? commit)
        {
            var target = commit.HasValue ? $$"""{"@id":"{{commit}}"}""" : "null";
            this.server.Expect(HttpMethod.Get, $"{this.ProjectUri}/branches/{this.branchId}")
                .Respond("application/json", $$"""{"@type":"Branch","@id":"{{this.branchId}}","head":{{target}} }""");
        }

        private void Elements(Guid commit, IReadOnlyList<string> elements)
        {
            this.server.Expect(HttpMethod.Get, $"{this.ProjectUri}/commits/{commit}/elements").Respond("application/json", $"[{string.Join(",", elements)}]");
        }

        private string ChangesUri(ModelChangeNotification change) => $"{this.ProjectUri}/commits/{change.CommitId}/changes";

        private MockedRequest Delta(ModelChangeNotification change, IReadOnlyList<string> versions)
        {
            return this.server.Expect(HttpMethod.Get, this.ChangesUri(change)).Respond("application/json", $"[{string.Join(",", versions)}]");
        }

        private ModelChangeNotification Change(Guid? parent = null)
        {
            return new ModelChangeNotification(this.projectId, this.branchId, Guid.NewGuid(), [parent ?? this.head]);
        }

        private static string Element(Guid id, string name) => $$"""{"@type":"Package","@id":"{{id}}","elementId":"{{id}}","declaredName":"{{name}}"}""";

        private static string Version(Guid id, string payload)
        {
            return $$"""{"@type":"DataVersion","@id":"{{Guid.NewGuid()}}","identity":{"@type":"DataIdentity","@id":"{{id}}"},"payload":{{payload}} }""";
        }

        private static HttpResponseMessage JsonResponse(string json) => new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
    }
}
