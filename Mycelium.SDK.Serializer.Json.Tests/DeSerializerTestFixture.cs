// ------------------------------------------------------------------------------------------------
//  <copyright file="DeSerializerTestFixture.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.Serializer.Json.Tests
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;

    using Microsoft.Extensions.Logging;

    using Mycelium.SDK.DTO;

    [TestFixture]
    public class DeSerializerTestFixture
    {
        private static readonly DeSerializer JsonDeSerializer = new();

        [Test]
        public void Verify_that_DTO_deserialization_applies_representative_mappings()
        {
            var branchProtectionRule = DeSerialize<BranchProtectionRule>("""
                                                                         {
                                                                           "mergeAllowedFor": [
                                                                             "VIEWER",
                                                                             "ADMINISTRATOR"
                                                                           ],
                                                                           "reviewRequired": true,
                                                                           "minimumRequiredApprovals": 2,
                                                                           "defaultReviewers": [
                                                                             "21000000-0000-0000-0000-000000000001",
                                                                             "21000000-0000-0000-0000-000000000002"
                                                                           ],
                                                                           "engineeringBranchId": "22000000-0000-0000-0000-000000000001",
                                                                           "@id": "20000000-0000-0000-0000-000000000001",
                                                                           "@type": "BranchProtectionRule"
                                                                         }
                                                                         """, BranchProtectionRuleDeSerializer.DeSerialize);

            var projectMember = DeSerialize<ProjectMember>("""
                                                           {
                                                             "activeOwnership": null,
                                                             "owns": [
                                                               "31000000-0000-0000-0000-000000000001"
                                                             ],
                                                             "role": "PARTICIPANT",
                                                             "user": "32000000-0000-0000-0000-000000000001",
                                                             "isOutsideCollaborator": true,
                                                             "@id": "30000000-0000-0000-0000-000000000001",
                                                             "@type": "ProjectMember"
                                                           }
                                                           """, ProjectMemberDeSerializer.DeSerialize);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(branchProtectionRule.Id, Is.EqualTo(Guid.Parse("20000000-0000-0000-0000-000000000001")));

                Assert.That(branchProtectionRule.DefaultReviewers, Is.EqualTo([
                    Guid.Parse("21000000-0000-0000-0000-000000000001"),
                    Guid.Parse("21000000-0000-0000-0000-000000000002"),
                ]));

                Assert.That(branchProtectionRule.EngineeringBranchId, Is.EqualTo(Guid.Parse("22000000-0000-0000-0000-000000000001")));

                Assert.That(branchProtectionRule.MergeAllowedFor, Is.EqualTo([
                    ProjectMemberRole.Viewer,
                    ProjectMemberRole.Administrator,
                ]));

                Assert.That(branchProtectionRule.MinimumRequiredApprovals, Is.EqualTo(2));

                Assert.That(branchProtectionRule.ReviewRequired, Is.True);

                Assert.That(projectMember.Id, Is.EqualTo(Guid.Parse("30000000-0000-0000-0000-000000000001")));

                Assert.That(projectMember.ActiveOwnership, Is.Null);

                Assert.That(projectMember.Owns, Is.EqualTo([
                    Guid.Parse("31000000-0000-0000-0000-000000000001"),
                ]));

                Assert.That(projectMember.Role, Is.EqualTo(ProjectMemberRole.Participant));

                Assert.That(projectMember.User, Is.EqualTo(Guid.Parse("32000000-0000-0000-0000-000000000001")));
            }
        }

        [Test]
        public async Task Verify_that_facade_deserializes_complete_object_and_array_payloads()
        {
            using var objectStream = OpenDataStream("OrganizationPolicy.json");

            var objectDtos = JsonDeSerializer.DeSerialize(objectStream).ToArray();

            var organizationPolicy = (OrganizationPolicy)objectDtos.Single();

            const string arrayPayload = """
                                        [
                                          {
                                            "@id": "70000000-0000-0000-0000-000000000002",
                                            "@type": "Comment"
                                          },
                                          {
                                            "@type": "ProjectMember",
                                            "@id": "70000000-0000-0000-0000-000000000003"
                                          }
                                        ]
                                        """;

            using var synchronousArrayStream = CreateStream(arrayPayload);

            var synchronousArrayDtos = JsonDeSerializer.DeSerialize(synchronousArrayStream).ToArray();

            using var asynchronousArrayStream = CreateStream(arrayPayload);

            var asynchronousArrayDtos = (await JsonDeSerializer.DeSerializeAsync(asynchronousArrayStream, CancellationToken.None)).ToArray();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(objectDtos, Has.Length.EqualTo(1));

                Assert.That(organizationPolicy.Id, Is.EqualTo(Guid.Parse("30000000-0000-0000-0000-000000000001")));

                Assert.That(organizationPolicy.AllowProjectCreation, Is.True);

                Assert.That(organizationPolicy.CreatedBy, Is.EqualTo(Guid.Parse("30000000-0000-0000-0000-000000000002")));

                Assert.That(organizationPolicy.CreatedOn, Is.EqualTo(new DateTime(2026, 9, 3, 12, 13, 14, DateTimeKind.Utc)));

                Assert.That(organizationPolicy.DefaultProjectLifecycleOnCreate, Is.EqualTo(ProjectLifecycleKind.Open));

                Assert.That(organizationPolicy.GrantReadOnlyViewForAudit, Is.False);

                Assert.That(organizationPolicy.UpdatedBy, Is.EqualTo(Guid.Parse("30000000-0000-0000-0000-000000000003")));

                Assert.That(organizationPolicy.UpdatedOn, Is.EqualTo(new DateTime(2026, 9, 4, 13, 14, 15, DateTimeKind.Utc)));

                Assert.That(synchronousArrayDtos, Has.Length.EqualTo(2));

                Assert.That(synchronousArrayDtos.Select(dto => dto.GetType()), Is.EqualTo(new[] { typeof(Comment), typeof(ProjectMember), }));

                Assert.That(synchronousArrayDtos.Select(dto => dto.Id),
                    Is.EqualTo(new[] { Guid.Parse("70000000-0000-0000-0000-000000000002"), Guid.Parse("70000000-0000-0000-0000-000000000003"), }));

                Assert.That(asynchronousArrayDtos.Select(dto => dto.GetType()), Is.EqualTo(synchronousArrayDtos.Select(dto => dto.GetType())));

                Assert.That(asynchronousArrayDtos.Select(dto => dto.Id), Is.EqualTo(synchronousArrayDtos.Select(dto => dto.Id)));

                Assert.That(objectStream.CanRead, Is.True);

                Assert.That(synchronousArrayStream.CanRead, Is.True);

                Assert.That(asynchronousArrayStream.CanRead, Is.True);
            }
        }

        [Test]
        public void Verify_that_facade_logs_only_absent_properties()
        {
            var id = Guid.Parse("74000000-0000-0000-0000-000000000001");

            const string payload = """
                                   {
                                     "@type": "Comment",
                                     "@id": "74000000-0000-0000-0000-000000000001",
                                     "status": "OPEN",
                                     "createdBy": "74000000-0000-0000-0000-000000000003",
                                     "createdOn": "2026-09-12T10:11:12.0000000Z",
                                     "owningReview": "74000000-0000-0000-0000-000000000006",
                                     "quotes": null,
                                     "replies": [],
                                     "targetElementId": "74000000-0000-0000-0000-000000000004",
                                     "updatedBy": "74000000-0000-0000-0000-000000000005",
                                     "updatedOn": "2026-09-12T11:12:13.0000000Z"
                                   }
                                   """;

            using var loggerFactory = new RecordingLoggerFactory();

            var deSerializer = new DeSerializer(loggerFactory);

            using var stream = CreateStream(payload);

            var comment = (Comment)deSerializer.DeSerialize(stream).Single();

            var logEntry = loggerFactory.Entries.Single();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(comment.Content, Is.Null);

                Assert.That(comment.Quotes, Is.Null);

                Assert.That(logEntry.CategoryName, Is.EqualTo("CommentDeSerializer"));

                Assert.That(logEntry.Level, Is.EqualTo(LogLevel.Debug));

                Assert.That(logEntry.Properties["PropertyName"], Is.EqualTo("content"));

                Assert.That(logEntry.Properties["DtoType"], Is.EqualTo("Comment"));

                Assert.That(logEntry.Properties["Id"], Is.EqualTo(id));
            }
        }

        [Test]
        public async Task Verify_that_facade_rejects_invalid_payloads_and_observes_cancellation()
        {
            var invalidPayloads = new[]
            {
                string.Empty, "null", "\"value\"", "{}", "[null]", "{", """
                                                                        {
                                                                          "@type": "Comment",
                                                                          "@id": "71000000-0000-0000-0000-000000000001"
                                                                        }
                                                                        {
                                                                          "@type": "Comment",
                                                                          "@id": "71000000-0000-0000-0000-000000000002"
                                                                        }
                                                                        """,
            };

            foreach (var payload in invalidPayloads)
            {
                using var stream = CreateStream(payload);

                Assert.That(() => JsonDeSerializer.DeSerialize(stream), Throws.InstanceOf<JsonException>(), payload);

                Assert.That(stream.CanRead, Is.True, payload);
            }

            var unsupportedFixtureNames = new[] { "Thing.json", "AuditableThing.json", "InvalidType.json", };

            foreach (var fixtureName in unsupportedFixtureNames)
            {
                using var stream = OpenDataStream(fixtureName);

                Assert.That(() => JsonDeSerializer.DeSerialize(stream), Throws.TypeOf<NotSupportedException>(), fixtureName);

                Assert.That(stream.CanRead, Is.True, fixtureName);
            }

            Assert.That(() => JsonDeSerializer.DeSerialize(null), Throws.TypeOf<ArgumentNullException>());

            await Assert.ThatAsync(() => JsonDeSerializer.DeSerializeAsync(null, CancellationToken.None), Throws.TypeOf<ArgumentNullException>());

            using var cancelledStream = OpenDataStream("OrganizationPolicy.json");

            using var cancellationTokenSource = new CancellationTokenSource();

            cancellationTokenSource.Cancel();

            await Assert.ThatAsync(() => JsonDeSerializer.DeSerializeAsync(cancelledStream, cancellationTokenSource.Token), Throws.TypeOf<OperationCanceledException>());

            Assert.That(cancelledStream.CanRead, Is.True);
        }

        [Test]
        public void Verify_that_invalid_metadata_is_rejected()
        {
            var missingType = """
                              {
                                "@id": "50000000-0000-0000-0000-000000000001"
                              }
                              """;

            var missingId = """
                            {
                              "@type": "Comment"
                            }
                            """;

            var nullType = """
                           {
                             "@type": null,
                             "@id": "50000000-0000-0000-0000-000000000001"
                           }
                           """;

            var incorrectType = """
                                {
                                  "@type": "comment",
                                  "@id": "50000000-0000-0000-0000-000000000001"
                                }
                                """;

            var duplicateType = """
                                {
                                  "@type": "Comment",
                                  "@type": "Comment",
                                  "@id": "50000000-0000-0000-0000-000000000001"
                                }
                                """;

            var duplicateId = """
                              {
                                "@type": "Comment",
                                "@id": "50000000-0000-0000-0000-000000000001",
                                "@id": "50000000-0000-0000-0000-000000000002"
                              }
                              """;

            var invalidId = """
                            {
                              "@type": "Comment",
                              "@id": "not-a-guid"
                            }
                            """;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => DeSerialize<Comment>(missingType, CommentDeSerializer.DeSerialize), Throws.TypeOf<JsonException>());

                Assert.That(() => DeSerialize<Comment>(missingId, CommentDeSerializer.DeSerialize), Throws.TypeOf<JsonException>());

                Assert.That(() => DeSerialize<Comment>(nullType, CommentDeSerializer.DeSerialize), Throws.TypeOf<JsonException>());

                Assert.That(() => DeSerialize<Comment>(incorrectType, CommentDeSerializer.DeSerialize), Throws.TypeOf<NotSupportedException>());

                Assert.That(() => DeSerialize<Comment>(duplicateType, CommentDeSerializer.DeSerialize), Throws.TypeOf<JsonException>());

                Assert.That(() => DeSerialize<Comment>(duplicateId, CommentDeSerializer.DeSerialize), Throws.TypeOf<JsonException>());

                Assert.That(() => DeSerialize<Comment>(invalidId, CommentDeSerializer.DeSerialize), Throws.TypeOf<JsonException>());
            }
        }

        [Test]
        public void Verify_that_invalid_property_values_are_rejected()
        {
            var invalidJsonValues = new[]
            {
                """
                {
                  "@type": "FunctionalProject",
                  "@id": "60000000-0000-0000-0000-000000000001",
                  "owningOrganization": "not-a-guid"
                }
                """,
                """
                {
                  "@type": "FunctionalProject",
                  "@id": "60000000-0000-0000-0000-000000000001",
                  "branchRules": {}
                }
                """,
                """
                {
                  "@type": "FunctionalProject",
                  "@id": "60000000-0000-0000-0000-000000000001",
                  "branchRules": [
                    null
                  ]
                }
                """,
                """
                {
                  "@type": "FunctionalProject",
                  "@id": "60000000-0000-0000-0000-000000000001",
                  "currentMode": "concurrent"
                }
                """,
                """
                {
                  "@type": "FunctionalProject",
                  "@id": "60000000-0000-0000-0000-000000000001",
                  "name": null
                }
                """,
                """
                {
                  "@type": "FunctionalProject",
                  "@id": "60000000-0000-0000-0000-000000000001",
                  "sharedPreferences": []
                }
                """,
                """
                {
                  "@type": "FunctionalProject",
                  "@id": "60000000-0000-0000-0000-000000000001",
                  "sharedPreferences": {
                    "key": null
                  }
                }
                """,
                """
                {
                  "@type": "FunctionalProject",
                  "@id": "60000000-0000-0000-0000-000000000001",
                  "sharedPreferences": {
                    "key": 1
                  }
                }
                """,
                """
                {
                  "@type": "FunctionalProject",
                  "@id": "60000000-0000-0000-0000-000000000001",
                  "sharedPreferences": {
                    "key": "first",
                    "key": "second"
                  }
                }
                """,
                """
                {
                  "@type": "FunctionalProject",
                  "@id": "60000000-0000-0000-0000-000000000001",
                  "branchRules": [
                    "61000000-0000-0000-0000-000000000001"
                  ]
                """,
            };

            using (Assert.EnterMultipleScope())
            {
                foreach (var json in invalidJsonValues)
                {
                    Assert.That(() => DeSerialize<FunctionalProject>(json, FunctionalProjectDeSerializer.DeSerialize), Throws.InstanceOf<JsonException>(), json);
                }
            }
        }

        [Test]
        public void Verify_that_property_reading_is_order_independent_case_sensitive_and_preserves_defaults()
        {
            var project = DeSerialize<FunctionalProject>("""
                                                         {
                                                           "name": "Expected name",
                                                           "Name": "Ignored because casing differs",
                                                           "unknown": {
                                                             "nested": [
                                                               1,
                                                               true,
                                                               {
                                                                 "value": "ignored"
                                                               }
                                                             ]
                                                           },
                                                           "sharedPreferences": {
                                                             "Key": "FIRST",
                                                             "key": "second"
                                                           },
                                                           "branchRules": [
                                                             "41000000-0000-0000-0000-000000000001",
                                                             "41000000-0000-0000-0000-000000000002"
                                                           ],
                                                           "currentMode": "CONCURRENT",
                                                           "lifecycle": "OPEN",
                                                           "visibility": "ORGANIZATION",
                                                           "description": "Runtime contract",
                                                           "owningOrganization": "42000000-0000-0000-0000-000000000001",
                                                           "engineeringProjectId": "43000000-0000-0000-0000-000000000001",
                                                           "policy": "44000000-0000-0000-0000-000000000001",
                                                           "createdBy": "45000000-0000-0000-0000-000000000001",
                                                           "createdOn": "2026-05-06T07:08:09.0000000Z",
                                                           "@id": "40000000-0000-0000-0000-000000000001",
                                                           "@type": "FunctionalProject"
                                                         }
                                                         """, FunctionalProjectDeSerializer.DeSerialize);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(project.Id, Is.EqualTo(Guid.Parse("40000000-0000-0000-0000-000000000001")));

                Assert.That(project.Name, Is.EqualTo("Expected name"));

                Assert.That(project.Description, Is.EqualTo("Runtime contract"));

                Assert.That(project.OwningOrganization, Is.EqualTo(Guid.Parse("42000000-0000-0000-0000-000000000001")));

                Assert.That(project.EngineeringProjectId, Is.EqualTo(Guid.Parse("43000000-0000-0000-0000-000000000001")));

                Assert.That(project.Policy, Is.EqualTo(Guid.Parse("44000000-0000-0000-0000-000000000001")));

                Assert.That(project.CreatedBy, Is.EqualTo(Guid.Parse("45000000-0000-0000-0000-000000000001")));

                Assert.That(project.CreatedOn, Is.EqualTo(new DateTime(2026, 5, 6, 7, 8, 9, DateTimeKind.Utc)));

                Assert.That(project.CurrentMode, Is.EqualTo(ProjectMode.Concurrent));

                Assert.That(project.Lifecycle, Is.EqualTo(ProjectLifecycleKind.Open));

                Assert.That(project.Visibility, Is.EqualTo(ProjectVisibility.Organization));

                Assert.That(project.BranchRules, Is.EqualTo([
                    Guid.Parse("41000000-0000-0000-0000-000000000001"),
                    Guid.Parse("41000000-0000-0000-0000-000000000002"),
                ]));

                Assert.That(project.SharedPreferences, Has.Count.EqualTo(2));

                Assert.That(project.SharedPreferences.Comparer, Is.SameAs(StringComparer.Ordinal));

                Assert.That(project.SharedPreferences["Key"], Is.EqualTo("FIRST"));

                Assert.That(project.SharedPreferences["key"], Is.EqualTo("second"));

                Assert.That(project.Defines, Is.Empty);

                Assert.That(project.Involves, Is.Empty);

                Assert.That(project.Reviews, Is.Empty);

                Assert.That(project.UpdatedBy, Is.EqualTo(Guid.Empty));

                Assert.That(project.UpdatedOn, Is.EqualTo(default(DateTime)));
            }
        }

        [Test]
        public void Verify_that_provider_and_enumeration_matching_is_exact()
        {
            var comment = DeSerialize<Comment>("""
                                               {
                                                 "@type": "Comment",
                                                 "@id": "10000000-0000-0000-0000-000000000001"
                                               }
                                               """, DeSerializationProvider.Provide("Comment"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(comment.Id, Is.EqualTo(Guid.Parse("10000000-0000-0000-0000-000000000001")));

                Assert.That(Read("\"ADMINISTRATOR\"", ProjectMemberRoleDeSerializer.DeSerialize), Is.EqualTo(ProjectMemberRole.Administrator));

                Assert.That(Read("null", ProjectMemberRoleDeSerializer.DeSerializeOrNull), Is.Null);

                Assert.That(() => DeSerializationProvider.Provide(null), Throws.TypeOf<ArgumentNullException>());

                Assert.That(() => DeSerializationProvider.Provide("comment"), Throws.TypeOf<NotSupportedException>());

                Assert.That(() => DeSerializationProvider.Provide("Unknown"), Throws.TypeOf<NotSupportedException>());

                Assert.That(() => Read("\"administrator\"", ProjectMemberRoleDeSerializer.DeSerialize), Throws.TypeOf<JsonException>());

                Assert.That(() => Read("\"UNKNOWN\"", ProjectMemberRoleDeSerializer.DeSerialize), Throws.TypeOf<JsonException>());

                Assert.That(() => Read("null", ProjectMemberRoleDeSerializer.DeSerialize), Throws.TypeOf<JsonException>());

                Assert.That(() => Read("1", ProjectMemberRoleDeSerializer.DeSerialize), Throws.TypeOf<JsonException>());
            }
        }

        private delegate T ReaderOperation<out T>(ref Utf8JsonReader reader);

        private static FileStream OpenDataStream(string fileName)
        {
            var path = Path.Combine(TestContext.CurrentContext.WorkDirectory, "Data", fileName);

            return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        }

        private static MemoryStream CreateStream(string json)
        {
            return new MemoryStream(Encoding.UTF8.GetBytes(json));
        }

        private static T Read<T>(string json, ReaderOperation<T> operation)
        {
            var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(json));

            if (!reader.Read())
            {
                throw new InvalidOperationException("The test JSON contains no value.");
            }

            return operation(ref reader);
        }

        private static T DeSerialize<T>(string json, DeSerializationProvider.DeSerializerAction operation) where T : IThing
        {
            var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(json));

            if (!reader.Read())
            {
                throw new InvalidOperationException("The test JSON contains no value.");
            }

            var result = operation(ref reader);

            Assert.That(reader.TokenType, Is.EqualTo(JsonTokenType.EndObject));

            return (T)result;
        }

        private sealed class RecordingLoggerFactory : ILoggerFactory
        {
            private readonly List<LogEntry> entries = [];

            internal IReadOnlyList<LogEntry> Entries
            {
                get { return this.entries; }
            }

            public void AddProvider(ILoggerProvider provider)
            {
            }

            public ILogger CreateLogger(string categoryName)
            {
                return new RecordingLogger(categoryName, this.entries);
            }

            public void Dispose()
            {
            }
        }

        private sealed class RecordingLogger : ILogger
        {
            private readonly string categoryName;

            private readonly ICollection<LogEntry> entries;

            internal RecordingLogger(string categoryName, ICollection<LogEntry> entries)
            {
                this.categoryName = categoryName;
                this.entries = entries;
            }

            public IDisposable BeginScope<TState>(TState state) where TState : notnull
            {
                return EmptyScope.Instance;
            }

            public bool IsEnabled(LogLevel logLevel)
            {
                return logLevel == LogLevel.Debug;
            }

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
            {
                var properties = state is IEnumerable<KeyValuePair<string, object>> structuredState
                    ? structuredState.Where(property => !string.Equals(property.Key, "{OriginalFormat}", StringComparison.Ordinal))
                        .ToDictionary(property => property.Key, property => property.Value, StringComparer.Ordinal)
                    : new Dictionary<string, object>(StringComparer.Ordinal);

                this.entries.Add(new LogEntry(this.categoryName, logLevel, properties));
            }
        }

        private sealed record LogEntry(string CategoryName, LogLevel Level, IReadOnlyDictionary<string, object> Properties);

        private sealed class EmptyScope : IDisposable
        {
            internal static EmptyScope Instance { get; } = new();

            public void Dispose()
            {
            }
        }
    }
}
