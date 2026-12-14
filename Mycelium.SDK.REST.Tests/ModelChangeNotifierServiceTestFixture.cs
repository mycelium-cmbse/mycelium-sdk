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
    using System.Net.Http;
    using System.Reactive.Linq;
    using System.Runtime.CompilerServices;
    using System.Threading;
    using System.Threading.Tasks;

    using ErrorOr;

    using Microsoft.Extensions.Logging.Abstractions;

    using Moq;

    using SysML2.NET.Core.DTO.Root.Elements;
    using SysML2.NET.Dal;
    using SysML2.NET.PSM;
    using SysML2.NET.PSM.DTO;

    using SySML2.NET.REST;

    using Package = SysML2.NET.Core.DTO.Kernel.Packages.Package;
    using PocoPackage = SysML2.NET.Core.POCO.Kernel.Packages.Package;

    [TestFixture]
    public sealed class ModelChangeNotifierServiceTestFixture
    {
        private static readonly Uri ServerAddress = new("http://localhost/api");

        private static readonly int[] ParentCounts = [0, 1, 2];

        private static readonly string[] InvalidDeltas = ["identity", "mismatch", "unsupported", "duplicate", "null"];

        private Mock<ISession> native;
        private Mock<IPsmApiClient> client;
        private Assembler assembler;
        private SessionService service;
        private Guid projectId;
        private Guid branchId;
        private Guid head;
        private IPsmApiClient connectedClient;
        private (Guid ProjectId, Guid BranchId)? nativeBranch;
        private (Guid ProjectId, Guid CommitId)? nativeCommit;

        [SetUp]
        public async Task SetUp()
        {
            this.projectId = Guid.NewGuid();
            this.branchId = Guid.NewGuid();
            this.head = Guid.NewGuid();
            this.client = new Mock<IPsmApiClient>(MockBehavior.Strict);
            this.native = new Mock<ISession>(MockBehavior.Strict);
            this.assembler = new Assembler();
            this.connectedClient = this.client.Object;
            this.native.SetupGet(x => x.Client).Returns(() => this.connectedClient);
            this.native.SetupGet(x => x.Assembler).Returns(this.assembler);
            this.nativeBranch = null;
            this.nativeCommit = null;
            this.native.SetupGet(x => x.CurrentBranch).Returns(() => this.nativeBranch);
            this.native.SetupGet(x => x.CurrentCommit).Returns(() => this.nativeCommit);
            this.native.Setup(x => x.LoadBranchHead(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .Returns(async (Guid project, Guid branch, CancellationToken token) =>
                {
                    var target = await this.client.Object.GetBranchesByProjectAndIdAsync(project, branch, token);
                    await this.LoadNativeFixtureAsync(project, target.Head, token);
                    this.nativeBranch = (project, branch);
                });
            this.native.Setup(x => x.LoadCommit(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .Returns(async (Guid project, Guid commit, CancellationToken token) =>
                {
                    await this.LoadNativeFixtureAsync(project, commit, token);
                    this.nativeBranch = null;
                });
            this.native.Setup(x => x.Open(ServerAddress, It.IsAny<CancellationToken>()))
                .Callback(() => this.connectedClient = this.client.Object).ReturnsAsync(new PagedResult<Project>());
            this.native.Setup(x => x.Close()).Callback(() =>
            {
                this.connectedClient = null;
                this.nativeBranch = null;
                this.nativeCommit = null;
                this.assembler.Synchronize([], this.assembler.Cache.Keys.ToArray());
            });
            this.service = new SessionService(this.native.Object, NullLogger<SessionService>.Instance);
            await this.service.OpenAsync(ServerAddress);
        }

        [TearDown]
        public async Task TearDown()
        {
            await this.service.DisposeAsync();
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
            this.Delta(first, [Version(Element(id, "After")), new DataVersion { Identity = new DataIdentity { Id = deletedId } }]);
            this.Delta(second, []);
            var observed = new List<Guid>();

            using var subscription = this.service.Applied.Subscribe(change =>
            {
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(this.service.LocalHead, Is.EqualTo(change.CommitId));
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
            }

            this.client.Verify(x => x.GetChangesByProjectCommitAsync(this.projectId, first.CommitId, It.IsAny<QueryParameters>(), It.IsAny<CancellationToken>()), Times.Once);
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
            }

            this.client.Verify(x => x.GetChangesByProjectCommitAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<QueryParameters>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public async Task VerifyThatAnEmptyBranchAcceptsItsInitialCommitAndDetachedLoadingClearsTheTarget()
        {
            await this.LoadBranchAsync(null);
            var change = new ModelChangeNotification(this.projectId, this.branchId, Guid.NewGuid(), []);
            this.Delta(change, []);
            var result = await this.service.ApplyAsync(change);
            Assert.That(result.IsError, Is.False);
            var id = Guid.NewGuid();
            this.Elements(this.head, [Element(id, "Historical")]);

            await this.service.ExecuteAsync((context, token) => context.LoadCommit(this.projectId, this.head, token));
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

            Assert.That(result.FirstError.Code, Is.EqualTo("Model.Scope"));
            this.client.Verify(x => x.GetChangesByProjectCommitAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<QueryParameters>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public async Task VerifyThatReopeningThePreviouslyLoadedCommitDoesNotUseTheStaleNativeLoadCache()
        {
            var id = Guid.NewGuid();
            await this.LoadBranchAsync(this.head, [Element(id, "Initial")]);
            var change = this.Change();
            this.Delta(change, [Version(Element(id, "Changed"))]);
            await this.service.ApplyAsync(change);

            await this.LoadBranchAsync(this.head, [Element(id, "Initial")]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(((PocoPackage)this.assembler.Cache[id].Value).DeclaredName, Is.EqualTo("Initial"));
                Assert.That(this.service.LocalHead, Is.EqualTo(this.head));
            }

            this.native.Verify(x => x.LoadBranchHead(this.projectId, this.branchId, It.IsAny<CancellationToken>()), Times.Exactly(2));
        }

        [Test]
        public async Task VerifyThatFailedLaterPagesLeaveTheModelAndHeadUnchangedAndCanBeRetried()
        {
            var id = Guid.NewGuid();
            await this.LoadBranchAsync(this.head, [Element(id, "Before")]);
            var change = this.Change();
            var next = new Page("next");
            this.client.Setup(x => x.GetChangesByProjectCommitAsync(this.projectId, change.CommitId, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PagedResult<DataVersion> { Records = [Version(Element(id, "After"))], Next = next });
            this.client.Setup(x => x.GetChangesByProjectCommitAsync(this.projectId, change.CommitId,
                    It.Is<QueryParameters>(p => p != null && p.PageAfter.HasValue && p.PageAfter.Value.Token == next.Token), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new HttpRequestException("Offline"));

            var failed = await this.service.ApplyAsync(change);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(failed.FirstError.Code, Is.EqualTo(SessionErrors.UnavailableCode), failed.FirstError.Metadata?[SessionErrors.ExceptionKey]?.ToString());
                Assert.That(this.service.LocalHead, Is.EqualTo(this.head));
                Assert.That(((PocoPackage)this.assembler.Cache[id].Value).DeclaredName, Is.EqualTo("Before"));
            }

            this.client.Setup(x => x.GetChangesByProjectCommitAsync(this.projectId, change.CommitId,
                    It.Is<QueryParameters>(p => p != null && p.PageAfter.HasValue && p.PageAfter.Value.Token == next.Token), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PagedResult<DataVersion>());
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
            var invalid = failure switch
            {
                "identity" => new DataVersion(),
                "mismatch" => new DataVersion { Identity = new DataIdentity { Id = Guid.NewGuid() }, Payload = Element(id, "Wrong") },
                "unsupported" => new DataVersion { Identity = new DataIdentity { Id = id }, Payload = new SysML2.NET.PIM.DTO.ExternalData { Id = id } },
                "duplicate" => Version(Element(id, "Duplicate")),
                _ => null
            };
            this.Delta(change, [Version(Element(id, "After")), invalid]);

            var result = await this.service.ApplyAsync(change);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.FirstError.Code, Is.EqualTo("Model.InvalidDelta"));
                Assert.That(this.service.LocalHead, Is.EqualTo(this.head));
                Assert.That(((PocoPackage)this.assembler.Cache[id].Value).DeclaredName, Is.EqualTo("Before"));
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task VerifyThatClosingOrReplacingTheConnectionRunsAfterAnAdmittedDelta(bool reconnect)
        {
            await this.LoadBranchAsync(this.head);
            var change = this.Change();
            var completion = new TaskCompletionSource<PagedResult<DataVersion>>(TaskCreationOptions.RunContinuationsAsynchronously);
            this.client.Setup(client => client.GetChangesByProjectCommitAsync(this.projectId, change.CommitId, null, It.IsAny<CancellationToken>())).Returns(completion.Task);
            var emissions = 0;
            using var subscription = this.service.Applied.Subscribe(_ => emissions++);
            var applying = this.service.ApplyAsync(change);
            var closing = this.service.CloseAsync();
            var reopening = reconnect ? this.service.OpenAsync(ServerAddress) : null;
            Assert.That(this.service.LocalHead, Is.EqualTo(this.head));
            completion.SetResult(new PagedResult<DataVersion>());
            var result = await applying;
            await closing;

            if (reopening != null)
            {
                await reopening;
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
            var completion = new TaskCompletionSource<PagedResult<DataVersion>>(TaskCreationOptions.RunContinuationsAsynchronously);
            this.client.Setup(x => x.GetChangesByProjectCommitAsync(this.projectId, first.CommitId, null, It.IsAny<CancellationToken>())).Returns(completion.Task);
            this.Delta(second, []);
            var observed = new List<Guid>();
            using (this.service.Applied.Subscribe(change => observed.Add(change.CommitId)))
            {
                var applyingFirst = this.service.ApplyAsync(first);
                var applyingSecond = this.service.ApplyAsync(second);
                this.client.Verify(x => x.GetChangesByProjectCommitAsync(this.projectId, second.CommitId, It.IsAny<QueryParameters>(), It.IsAny<CancellationToken>()), Times.Never);
                completion.SetResult(new PagedResult<DataVersion>());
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
                this.client.Setup(x => x.GetChangesByProjectCommitAsync(this.projectId, change.CommitId, null, It.IsAny<CancellationToken>()))
                    .Returns(() =>
                    {
                        cancellation.Cancel();
                        return Task.FromResult(new PagedResult<DataVersion>());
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
            await this.LoadBranchAsync(this.head);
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
            WeakReference reference = null;
            var change = this.Change();
            this.client.Setup(x => x.GetChangesByProjectCommitAsync(this.projectId, change.CommitId, null, It.IsAny<CancellationToken>()))
                .Returns(() =>
                {
                    var payload = Element(Guid.NewGuid(), "Transient");
                    reference = new WeakReference(payload);
                    return Task.FromResult(new PagedResult<DataVersion> { Records = [Version(payload)] });
                });
            await this.service.ApplyAsync(change);
            this.client.Invocations.Clear();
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

        [Test]
        public async Task VerifyThatAnAssemblerFailureInvalidatesTheRevisionWithoutPublishingOrPretendingRollback()
        {
            await this.LoadBranchAsync(this.head);
            var change = this.Change();
            this.Delta(change, [Version(Element(Guid.NewGuid(), "Partial"))]);
            var failing = new Mock<IAssembler>(MockBehavior.Strict);
            failing.Setup(x => x.Synchronize(It.IsAny<IEnumerable<SysML2.NET.PIM.DTO.DataVersion>>()))
                .Callback<IEnumerable<SysML2.NET.PIM.DTO.DataVersion>>(versions =>
                {
                    this.assembler.Synchronize(versions);
                    throw new InvalidOperationException("Assembly interrupted");
                });
            this.native.SetupGet(x => x.Assembler).Returns(failing.Object);
            var emissions = 0;
            using var subscription = this.service.Applied.Subscribe(_ => emissions++);

            var result = await this.service.ApplyAsync(change);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result.FirstError.Code, Is.EqualTo(SessionErrors.FailedCode));
                Assert.That(this.service.ActiveBranch, Is.Null);
                Assert.That(this.service.LocalHead, Is.Null);
                Assert.That(emissions, Is.Zero);
            }
        }

        [Test]
        public async Task VerifyThatModelLoadPagingFailuresKeepTheirOriginalSessionClassification()
        {
            await this.LoadBranchAsync(this.head);
            var otherCommit = Guid.NewGuid();
            this.client.Setup(x => x.GetElementsByProjectCommitAsync(this.projectId, otherCommit, null, null, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new HttpRequestException("Offline"));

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
            var completion = new TaskCompletionSource<PagedResult<IElement>>(TaskCreationOptions.RunContinuationsAsynchronously);
            this.client.Setup(client => client.GetElementsByProjectCommitAsync(this.projectId, otherCommit, null, null, It.IsAny<CancellationToken>())).Returns(completion.Task);
            var loading = this.service.ExecuteAsync((context, token) => context.LoadCommit(this.projectId, otherCommit, token));
            var closing = this.service.CloseAsync();
            Assert.That(this.service.CurrentCommit, Is.EqualTo((this.projectId, this.head)));
            completion.SetResult(new PagedResult<IElement> { Records = [Element(Guid.NewGuid(), "Retired")] });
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
            await this.LoadBranchAsync(this.head);
            var otherCommit = Guid.NewGuid();
            this.Elements(otherCommit, [Element(Guid.NewGuid(), "Replacement")]);
            var failing = new Mock<IAssembler>(MockBehavior.Strict);
            failing.SetupGet(assembler => assembler.Cache).Returns(this.assembler.Cache);
            failing.Setup(assembler => assembler.Synchronize(It.IsAny<IEnumerable<IElement>>(), It.IsAny<IEnumerable<Guid>>()))
                .Throws(new InvalidOperationException("Assembly interrupted"));
            this.native.SetupGet(connection => connection.Assembler).Returns(failing.Object);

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
            await Assert.ThatAsync(() => this.service.LoadBranchHead(Guid.Empty, this.branchId, CancellationToken.None), Throws.ArgumentException);
            await Assert.ThatAsync(() => this.service.LoadBranchHead(this.projectId, Guid.Empty, CancellationToken.None), Throws.ArgumentException);
            await Assert.ThatAsync(() => this.service.LoadCommit(Guid.Empty, this.head, CancellationToken.None), Throws.ArgumentException);
            await Assert.ThatAsync(() => this.service.LoadCommit(this.projectId, Guid.Empty, CancellationToken.None), Throws.ArgumentException);

            await this.service.CloseAsync();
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
            await this.LoadBranchAsync(this.head);
            var first = this.Change();
            var second = this.Change(first.CommitId);
            var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var response = new TaskCompletionSource<PagedResult<DataVersion>>(TaskCreationOptions.RunContinuationsAsynchronously);
            var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            this.client.Setup(client => client.GetChangesByProjectCommitAsync(this.projectId, first.CommitId, null, It.IsAny<CancellationToken>()))
                .Returns(() =>
                {
                    entered.TrySetResult();
                    return response.Task;
                });
            this.native.Setup(connection => connection.Close()).Callback(() =>
            {
                this.connectedClient = null;
                this.nativeBranch = null;
                this.nativeCommit = null;
                this.assembler.Synchronize([], this.assembler.Cache.Keys.ToArray());
                closed.TrySetResult();
            });
            var emissions = 0;
            using var subscription = this.service.Applied.Subscribe(_ => emissions++);
            var active = this.service.ApplyAsync(first);
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
            var pending = this.service.ApplyAsync(second);
            await Task.WhenAll(Task.Run(this.service.Dispose), Task.Run(this.service.Dispose)).WaitAsync(TimeSpan.FromSeconds(10));
            var rejected = await this.service.GetProjectsAsync();
            response.SetResult(new PagedResult<DataVersion>());
            var applied = await active.WaitAsync(TimeSpan.FromSeconds(10));
            var skipped = await pending.WaitAsync(TimeSpan.FromSeconds(10));
            await closed.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await this.service.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(applied.IsError, Is.False);
                Assert.That(skipped.FirstError.Metadata[SessionErrors.ExceptionKey], Is.TypeOf<ObjectDisposedException>());
                Assert.That(rejected.FirstError.Metadata[SessionErrors.ExceptionKey], Is.TypeOf<ObjectDisposedException>());
                Assert.That(emissions, Is.Zero);
                Assert.That(this.service.LocalHead, Is.Null);
                Assert.That(this.service.ServerAddress, Is.Null);
            }

            this.client.Verify(client => client.GetChangesByProjectCommitAsync(this.projectId, second.CommitId, It.IsAny<QueryParameters>(), It.IsAny<CancellationToken>()), Times.Never);
            this.native.Verify(connection => connection.Close(), Times.Once);
        }
        [Test]
        public async Task VerifyThatCancelledModelLoadingPreservesThePublishedRevisionAndFollowingWorkContinues()
        {
            await this.LoadBranchAsync(this.head);
            var branch = this.service.ActiveBranch;
            var otherCommit = Guid.NewGuid();
            using var cancellation = new CancellationTokenSource();
            this.client.Setup(client => client.GetElementsByProjectCommitAsync(this.projectId, otherCommit, null, null, It.IsAny<CancellationToken>()))
                .Returns(async () =>
                {
                    await cancellation.CancelAsync();
                    return new PagedResult<IElement> { Records = [Element(Guid.NewGuid(), "Cancelled")] };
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
        private async Task LoadNativeFixtureAsync(Guid project, Guid? commit, CancellationToken token)
        {
            if (commit is { } cached && this.nativeCommit == (project, cached))
            {
                return;
            }

            var elements = commit is { } id
                ? (await this.client.Object.GetElementsByProjectCommitAsync(project, id, cancellationToken: token)).Records
                : [];

            token.ThrowIfCancellationRequested();
            this.native.Object.Assembler.Synchronize(elements, this.assembler.Cache.Keys.Except(elements.Select(element => element.Id)).ToArray());
            this.nativeCommit = commit is { } headId ? (project, headId) : null;
        }

        private async Task LoadBranchAsync(Guid? commit, IReadOnlyList<IElement> elements = null)
        {
            this.client.Setup(x => x.GetBranchesByProjectAndIdAsync(this.projectId, this.branchId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Branch { Id = this.branchId, Head = commit });

            if (commit is { } id)
            {
                this.Elements(id, elements ?? []);
            }

            var loaded = await this.service.ExecuteAsync((context, token) => context.LoadBranchHead(this.projectId, this.branchId, token));
            Assert.That(loaded.IsError, Is.False, loaded.IsError ? loaded.FirstError.Description : "Branch loaded.");
        }

        private void Elements(Guid commit, IReadOnlyList<IElement> elements)
        {
            this.client.Setup(x => x.GetElementsByProjectCommitAsync(this.projectId, commit, It.IsAny<bool?>(), It.IsAny<QueryParameters>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PagedResult<IElement> { Records = elements });
        }

        private void Delta(ModelChangeNotification change, IReadOnlyList<DataVersion> versions)
        {
            this.client.Setup(x => x.GetChangesByProjectCommitAsync(this.projectId, change.CommitId, It.IsAny<QueryParameters>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PagedResult<DataVersion> { Records = versions });
        }

        private ModelChangeNotification Change(Guid? parent = null)
        {
            return new ModelChangeNotification(this.projectId, this.branchId, Guid.NewGuid(), [parent ?? this.head]);
        }

        private static Package Element(Guid id, string name)
        {
            return new Package { Id = id, ElementId = id.ToString(), DeclaredName = name };
        }

        private static DataVersion Version(Package payload)
        {
            return new DataVersion { Id = Guid.NewGuid(), Identity = new DataIdentity { Id = payload.Id }, Payload = payload };
        }
    }
}
