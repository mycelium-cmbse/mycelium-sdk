// ------------------------------------------------------------------------------------------------
//  <copyright file="ErrorExtensionsTestFixture.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.REST.Tests
{
    using System;
    using System.Net.Http;
    using System.Threading;

    using ErrorOr;

    [TestFixture]
    public sealed class ErrorExtensionsTestFixture
    {
        [Test]
        public void VerifyThatOnlyMatchingExceptionsAreReturned()
        {
            var cause = new HttpRequestException("Offline");
            var failure = SessionErrors.FromException(cause, CancellationToken.None);
            var missing = Error.Failure(metadata: []);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(failure.TryGetException<HttpRequestException>(out var original), Is.True);
                Assert.That(original, Is.SameAs(cause));
                Assert.That(failure.TryGetException<ArgumentException>(out var mismatch), Is.False);
                Assert.That(mismatch, Is.Null);
                Assert.That(missing.TryGetException<Exception>(out _), Is.False);
                Assert.That(SessionErrors.NotOpen.TryGetException<Exception>(out _), Is.False);
            }
        }

        [Test]
        public void VerifyThatCancellationClassificationDependsOnTheCallerToken()
        {
            var cause = new OperationCanceledException();
            var cancelled = SessionErrors.FromException(cause, new CancellationToken(true));
            var timeout = SessionErrors.FromException(cause, CancellationToken.None);
            var unexpected = SessionErrors.FromException(new InvalidOperationException("Not a cursor error."), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(cancelled.Code, Is.EqualTo(SessionErrors.CancelledCode));
                Assert.That(timeout.Code, Is.EqualTo(SessionErrors.UnavailableCode));
                Assert.That(unexpected.Code, Is.EqualTo(SessionErrors.FailedCode));
            }
        }
    }
}
