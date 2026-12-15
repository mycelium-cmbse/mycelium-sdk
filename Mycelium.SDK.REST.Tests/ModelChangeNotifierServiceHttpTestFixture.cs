// ------------------------------------------------------------------------------------------------
//  <copyright file="ModelChangeNotifierServiceHttpTestFixture.cs" company="Starion Group S.A.">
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
    using System.Net;
    using System.Net.Http;
    using System.Reactive.Linq;
    using System.Threading.Tasks;

    using Microsoft.Extensions.Logging.Abstractions;

    using Moq;

    using RichardSzalay.MockHttp;

    using SysML2.NET.Dal;
    using SysML2.NET.Serializer.Json;

    using SySML2.NET.REST;

    using Package = SysML2.NET.Core.POCO.Kernel.Packages.Package;

    [TestFixture]
    public sealed class ModelChangeNotifierServiceHttpTestFixture
    {
        [Test]
        public async Task VerifyThatTheNativeClientReadsPagedChangesAndExplicitWireDeletionsBeforePublication()
        {
            using var server = new MockHttpMessageHandler();
            var factory = new Mock<IHttpClientFactory>(MockBehavior.Strict);
            factory.Setup(x => x.CreateClient(It.IsAny<string>())).Returns(() => server.ToHttpClient());
            var assembler = new Assembler();
            var native = new Session(factory.Object, new DeSerializer(), new Serializer(), assembler);
            var session = new SessionService(native, NullLogger<SessionService>.Instance);
            var notifier = new ModelChangeNotifierService(session, NullLogger<ModelChangeNotifierService>.Instance);
            var project = Guid.NewGuid();
            var branch = Guid.NewGuid();
            var head = Guid.NewGuid();
            var commit = Guid.NewGuid();
            var retained = Guid.NewGuid();
            var deleted = Guid.NewGuid();
            var projectUri = $"http://localhost/api/projects/{project}";
            var changesUri = $"{projectUri}/commits/{commit}/changes";
            server.Expect(HttpMethod.Get, "http://localhost/api/projects").Respond("application/json", "[]");
            server.Expect(HttpMethod.Get, $"{projectUri}/branches/{branch}")
                .Respond("application/json", $$$"""{"@type":"Branch","@id":"{{{branch}}}","head":{"@id":"{{{head}}}"}}""");
            server.Expect(HttpMethod.Get, $"{projectUri}/commits/{head}/elements").Respond("application/json",
                $$$"""[{"@type":"Package","@id":"{{{retained}}}","elementId":"{{{retained}}}","declaredName":"Before"},{"@type":"Package","@id":"{{{deleted}}}","elementId":"{{{deleted}}}"}]""");

            try
            {
                var opened = await session.OpenAsync(new Uri("http://localhost/api"));
                Assert.That(opened.IsError, Is.False);
                var loaded = await session.ExecuteAsync((context, token) => context.LoadBranchHead(project, branch, token));
                Assert.That(loaded.IsError, Is.False, loaded.IsError ? loaded.FirstError.Description : "Branch loaded.");
                var original = assembler.Cache[retained].Value;
                var link = new KeyValuePair<string, string>("Link", $"<{changesUri}?page%5Bafter%5D=next>; rel=\"next\"");
                server.Expect(HttpMethod.Get, changesUri).WithExactQueryString("").Respond(HttpStatusCode.OK, [link], "application/json",
                    $$$"""[{"@type":"DataVersion","@id":"{{{Guid.NewGuid()}}}","identity":{"@type":"DataIdentity","@id":"{{{retained}}}"},"payload":{"@type":"Package","@id":"{{{retained}}}","elementId":"{{{retained}}}","declaredName":"After"}}]""");
                server.Expect(HttpMethod.Get, changesUri).WithQueryString("page[after]", "next").Respond("application/json",
                    $$$"""[{"@type":"DataVersion","@id":"{{{Guid.NewGuid()}}}","identity":{"@type":"DataIdentity","@id":"{{{deleted}}}"},"payload":null}]""");
                var emissions = 0;
                using var subscription = notifier.Applied.Subscribe(_ =>
                {
                    using (Assert.EnterMultipleScope())
                    {
                        Assert.That(assembler.Cache[retained].Value, Is.SameAs(original));
                        Assert.That(((Package)original).DeclaredName, Is.EqualTo("After"));
                        Assert.That(assembler.Cache.ContainsKey(deleted), Is.False);
                        Assert.That(notifier.LocalHead, Is.EqualTo(commit));
                        Assert.That(native.CurrentCommit, Is.EqualTo(session.CurrentCommit));
                    }

                    emissions++;
                });

                var result = await notifier.ApplyAsync(new ModelChangeNotification(project, branch, commit, [head]));

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(result.IsError, Is.False, result.IsError ? result.FirstError.Description : "Delta applied.");
                    Assert.That(emissions, Is.EqualTo(1));
                }

                server.Expect(HttpMethod.Get, $"{projectUri}/commits/{head}/diff").WithQueryString("baseCommitId", commit.ToString()).Respond(HttpStatusCode.NotImplemented);
                server.Expect(HttpMethod.Get, $"{projectUri}/commits/{head}/elements").Respond("application/json",
                    $$$"""[{"@type":"Package","@id":"{{{retained}}}","elementId":"{{{retained}}}","declaredName":"Before"}]""");
                var reloaded = await session.ExecuteAsync((context, token) => context.LoadCommit(project, head, token));

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(reloaded.IsError, Is.False);
                    Assert.That(session.CurrentBranch, Is.Null);
                    Assert.That(notifier.LocalHead, Is.EqualTo(head));
                    Assert.That(((Package)original).DeclaredName, Is.EqualTo("Before"));
                }

                server.VerifyNoOutstandingExpectation();
            }
            finally
            {
                await session.DisposeAsync();
            }
        }
    }
}
