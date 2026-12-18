// ------------------------------------------------------------------------------------------------
//  <copyright file="OperationQueueTestFixture.cs" company="Starion Group S.A.">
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
    using System.Threading;
    using System.Threading.Tasks;

    [TestFixture]
    public sealed class OperationQueueTestFixture
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

        [Test]
        public async Task VerifyThatTheReaderDrainsInOrderAndRejectsLateSubmissions()
        {
            var queue = new OperationQueue();
            var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var release = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
            var order = new List<int>();
            var first = queue.EnqueueAsync(_ =>
            {
                entered.SetResult();
                return release.Task;
            }, CancellationToken.None);

            await entered.Task.WaitAsync(Timeout);
            var second = queue.EnqueueAsync(_ =>
            {
                order.Add(2);
                return Task.FromResult("two");
            }, CancellationToken.None);
            var third = queue.EnqueueAsync(_ =>
            {
                order.Add(3);
                return Task.FromResult(3);
            }, CancellationToken.None);
            var drain = queue.DisposeAsync().AsTask();
            var repeated = Task.Run(async () => await queue.DisposeAsync());

            try
            {
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(second.IsCompleted, Is.False);
                    Assert.That(drain.IsCompleted, Is.False);
                    Assert.That(repeated.IsCompleted, Is.False);
                    await Assert.ThatAsync(() => queue.EnqueueAsync(_ => Task.FromResult(4), CancellationToken.None), Throws.TypeOf<ObjectDisposedException>());
                }
            }
            finally
            {
                release.SetResult(1);
            }

            await Task.WhenAll(drain, repeated).WaitAsync(Timeout);
            var one = await first;
            var two = await second;
            var three = await third;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(one, Is.EqualTo(1));
                Assert.That(two, Is.EqualTo("two"));
                Assert.That(three, Is.EqualTo(3));
                Assert.That(order, Is.EqualTo<int[]>([2, 3]), "Accepted operations must finish in admission order.");
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task VerifyThatCancellationSkipsPendingWorkButDoesNotAbandonTheActiveOperation(bool retire)
        {
            await using var queue = new OperationQueue();
            using var lifetime = new CancellationTokenSource();
            using var caller = new CancellationTokenSource();
            var entered = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
            var release = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
            var ran = false;
            var active = queue.EnqueueAsync(token =>
            {
                entered.SetResult(token);
                return release.Task;
            }, lifetime.Token, caller.Token);
            var linked = await entered.Task.WaitAsync(Timeout);
            var pending = queue.EnqueueAsync(_ =>
            {
                ran = true;
                return Task.FromResult(0);
            }, lifetime.Token, caller.Token);
            var following = queue.EnqueueAsync(_ => Task.FromResult(3), CancellationToken.None);

            try
            {
                await (retire ? lifetime : caller).CancelAsync();
                await Assert.ThatAsync(() => pending.WaitAsync(Timeout), Throws.InstanceOf<OperationCanceledException>());

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(linked.IsCancellationRequested, Is.True);
                    Assert.That(active.IsCompleted, Is.False);
                    Assert.That(following.IsCompleted, Is.False);
                }
            }
            finally
            {
                release.SetResult(1);
            }

            var result = await active.WaitAsync(Timeout);
            var next = await following.WaitAsync(Timeout);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.EqualTo(1));
                Assert.That(next, Is.EqualTo(3));
                Assert.That(ran, Is.False);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task VerifyThatActiveCancellationUsesTheOwningToken(bool retire)
        {
            await using var queue = new OperationQueue();
            using var lifetime = new CancellationTokenSource();
            using var caller = new CancellationTokenSource();
            var owner = retire ? lifetime : caller;
            var work = queue.EnqueueAsync<int>(async token =>
            {
                await owner.CancelAsync();
                token.ThrowIfCancellationRequested();
                return 1;
            }, lifetime.Token, caller.Token);

            await Assert.ThatAsync(() => work.WaitAsync(Timeout), Throws.InstanceOf<OperationCanceledException>()
                .With.Property(nameof(OperationCanceledException.CancellationToken)).EqualTo(owner.Token));
            Assert.That(work.IsCanceled, Is.True);
        }

        [Test]
        public async Task VerifyThatTransportCancellationDoesNotReplaceTheOriginalTimeout()
        {
            await using var queue = new OperationQueue();
            var cause = new TimeoutException();
            var timeout = new TaskCanceledException("Request timed out", cause, new CancellationToken(true));
            var failed = queue.EnqueueAsync(_ => Task.FromException<int>(timeout), CancellationToken.None);
            var following = queue.EnqueueAsync(_ => Task.FromResult(42), CancellationToken.None);

            await Assert.ThatAsync(() => failed.WaitAsync(Timeout), Throws.Exception.SameAs(timeout));
            var next = await following.WaitAsync(Timeout);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(failed.IsFaulted, Is.True);
                Assert.That(failed.Exception.InnerException.Message, Is.EqualTo(timeout.Message));
                Assert.That(failed.Exception.InnerException.InnerException, Is.SameAs(cause));
                Assert.That(next, Is.EqualTo(42));
            }
        }


        [Test]
        public async Task VerifyThatFaultsAndCancellationDoNotStopTheReader()
        {
            await using var queue = new OperationQueue();
            var failure = new InvalidOperationException("Failed work");
            var failed = queue.EnqueueAsync<int>(_ => throw failure, CancellationToken.None);
            var cancelled = queue.EnqueueAsync(_ => Task.FromCanceled<int>(new CancellationToken(true)), CancellationToken.None);
            var following = queue.EnqueueAsync(_ => Task.FromResult(42), CancellationToken.None);

            await Assert.ThatAsync(() => failed.WaitAsync(Timeout), Throws.Exception.SameAs(failure));
            await Assert.ThatAsync(() => cancelled.WaitAsync(Timeout), Throws.InstanceOf<OperationCanceledException>());
            var result = await following.WaitAsync(Timeout);
            Assert.That(result, Is.EqualTo(42));
        }
    }
}
