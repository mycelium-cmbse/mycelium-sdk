// ------------------------------------------------------------------------------------------------
//  <copyright file="PropertyExtensionTestFixture.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.CodeGenerator.Tests.Extensions
{
    using Mycelium.SDK.CodeGenerator.Extensions;
    using Mycelium.SDK.CodeGenerator.Tests.Generators.UmlHandleBarsGenerators;

    using uml4net.Classification;
    using uml4net.SimpleClassifiers;
    using uml4net.StructuredClassifiers;
    using uml4net.Values;

    [TestFixture]
    public class PropertyExtensionTestFixture
    {
        private IClass[] classes = [];
        private IProperty roleProperty;

        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            var result = GeneratorSetupFixture.ReadFunctionalData();
            var functionalData = GeneratorSetupFixture.QueryFunctionalDataPackage(result);

            this.classes = functionalData.PackagedElement.OfType<IClass>()
                .ToArray();

            this.roleProperty = this.QueryProperty("ProjectMember", "role");
        }

        [Test]
        public void Verify_that_QueryPocoTypeName_applies_multiplicity_and_nullability()
        {
            var optionalInteger = new Property { XmiId = "optional-integer", Name = "optionalInteger", Type = new PrimitiveType { XmiId = "integer-type", Name = "Integer" } };

            optionalInteger.LowerValue.Add(new LiteralInteger { Value = 0 });

            var optionalEnumeration = new Property { XmiId = "optional-enumeration", Name = "optionalEnumeration", Type = new Enumeration { XmiId = "enumeration-type", Name = "OptionalKind" } };

            optionalEnumeration.LowerValue.Add(new LiteralInteger { Value = 0 });

            var optionalReference = new Property { XmiId = "optional-reference", Name = "optionalReference", Type = new Class { XmiId = "referenced-class", Name = "ReferencedClass" } };

            optionalReference.LowerValue.Add(new LiteralInteger { Value = 0 });

            var manyStrings = new Property { XmiId = "many-strings", Name = "manyStrings", Type = new PrimitiveType { XmiId = "string-type", Name = "String" } };

            manyStrings.UpperValue.Add(new LiteralUnlimitedNatural { Value = "*" });

            var guidClassReference = new Property { XmiId = "guid-class-reference", Name = "guidClassReference", Type = new Class { XmiId = "guid-class", Name = "Guid" } };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(optionalInteger.QueryPocoTypeName(), Is.EqualTo("int?"));
                Assert.That(optionalEnumeration.QueryPocoTypeName(), Is.EqualTo("OptionalKind?"));
                Assert.That(optionalReference.QueryPocoTypeName(), Is.EqualTo("IReferencedClass"));
                Assert.That(manyStrings.QueryPocoTypeName(), Is.EqualTo("List<string>"));
                Assert.That(guidClassReference.QueryPocoTypeName(), Is.EqualTo("IGuid"));
            }
        }

        [Test]
        public void Verify_that_QueryPocoTypeName_maps_the_FunctionalData_contract()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(this.QueryProperty("ProjectMember", "activeOwnership")
                    .QueryPocoTypeName(), Is.EqualTo("IOwnership"));

                Assert.That(this.QueryProperty("ProjectMember", "owns")
                    .QueryPocoTypeName(), Is.EqualTo("List<IOwnership>"));

                Assert.That(this.QueryProperty("ProjectMember", "role")
                    .QueryPocoTypeName(), Is.EqualTo("ProjectMemberRole"));

                Assert.That(this.QueryProperty("BranchProtectionRule", "mergeAllowedFor")
                    .QueryPocoTypeName(), Is.EqualTo("List<ProjectMemberRole>"));

                Assert.That(this.QueryProperty("Thing", "id")
                    .QueryPocoTypeName(), Is.EqualTo("Guid"));

                Assert.That(this.QueryProperty("AuditableThing", "createdOn")
                    .QueryPocoTypeName(), Is.EqualTo("DateTime"));

                Assert.That(this.QueryProperty("BranchProtectionRule", "minimumRequiredApprovals")
                    .QueryPocoTypeName(), Is.EqualTo("int"));

                Assert.That(this.QueryProperty("BranchProtectionRule", "name")
                    .QueryPocoTypeName(), Is.EqualTo("string"));

                Assert.That(this.QueryProperty("FunctionalProject", "sharedPreferences")
                    .QueryPocoTypeName(), Is.EqualTo("Dictionary<string,string>"));
            }
        }

        [Test]
        public void Verify_that_QueryPocoTypeName_rejects_a_null_property()
        {
            IProperty property = null;

            Assert.That(() => property.QueryPocoTypeName(), Throws.ArgumentNullException);
        }

        [Test]
        public void Verify_that_QueryPocoTypeName_rejects_an_unsupported_type()
        {
            var property = new Property { XmiId = "property-id", Name = "unsupported", Type = new DataType { XmiId = "unsupported-type", Name = "UnsupportedType" } };

            Assert.That(() => property.QueryPocoTypeName(), Throws.TypeOf<InvalidOperationException>()
                .With.Message.EqualTo("Property 'unsupported' has unsupported UML type 'UnsupportedType'."));
        }

        [Test]
        public void VerifyThatTheValueAssignedToAManagedPropertyFollowsItsOnActionAndItsType()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(this.QueryProperty("AuditableThing", "createdOn").QueryIsAssignedTimestamp(), Is.True);
                Assert.That(this.QueryProperty("AuditableThing", "createdOn").QueryIsAssignedReference(), Is.False);
                Assert.That(this.QueryProperty("AuditableThing", "updatedBy").QueryIsAssignedReference(), Is.True);
                Assert.That(this.QueryProperty("AuditableThing", "updatedBy").QueryIsAssignedTimestamp(), Is.False);
                Assert.That(this.QueryProperty("Invitation", "status").QueryIsAssignedReference(), Is.False);
                Assert.That(this.QueryProperty("Invitation", "status").QueryIsAssignedTimestamp(), Is.False);
            }
        }

        [Test]
        public void VerifyThatAssignedValueAndUniquenessQueriesRejectNullProperties()
        {
            IProperty property = null;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => property.QueryIsAssignedReference(), Throws.ArgumentNullException);
                Assert.That(() => property.QueryIsAssignedTimestamp(), Throws.ArgumentNullException);
                Assert.That(() => property.QueryIsUniquelyIndexed(), Throws.ArgumentNullException);
            }
        }

        [Test]
        public void Verify_that_QueryPropertyName_preserves_the_FunctionalData_contract() => Assert.That(this.roleProperty.QueryPropertyName(), Is.EqualTo("Role"));

        [Test]
        public void Verify_that_QueryPropertyName_rejects_a_null_property()
        {
            IProperty property = null;

            Assert.That(() => property.QueryPropertyName(), Throws.ArgumentNullException);
        }

        [TestCase("UUID", "Guid", "Guid?")]
        [TestCase("URI", "Uri", "Uri")]
        [TestCase("DateTime", "DateTime", "DateTime?")]
        [TestCase("Dictionary<string,string>", "Dictionary<string,string>", "Dictionary<string,string>")]
        public void VerifyThatCustomPrimitivesPreserveScalarNullabilityAndCollections(string modelTypeName, string elementTypeName, string optionalTypeName)
        {
            var property = new Property { XmiId = "custom-value", Name = "customValue", Type = new PrimitiveType { XmiId = "custom-type", Name = modelTypeName } };

            property.LowerValue.Add(new LiteralInteger { Value = 1 });
            property.UpperValue.Add(new LiteralUnlimitedNatural { Value = "1" });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(property.QueryDtoTypeName(), Is.EqualTo(elementTypeName));

                if (modelTypeName == "URI")
                {
                    Assert.That(property.QueryPocoTypeName(), Is.EqualTo(elementTypeName));
                }
            }

            property.LowerValue.Clear();
            property.LowerValue.Add(new LiteralInteger { Value = 0 });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(property.QueryDtoTypeName(), Is.EqualTo(optionalTypeName));
                Assert.That(property.QueryPocoTypeName(), Is.EqualTo(optionalTypeName));
            }

            property.UpperValue.Clear();
            property.UpperValue.Add(new LiteralUnlimitedNatural { Value = "*" });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(property.QueryDtoTypeName(), Is.EqualTo($"List<{elementTypeName}>"));
                Assert.That(property.QueryPocoTypeName(), Is.EqualTo($"List<{elementTypeName}>"));
            }
        }

        [Test]
        public void Verify_that_both_ends_of_a_one_to_one_composition_are_stored_in_their_own_columns()
        {
            var (owner, part, ownerEnd, partEnd) = CreateOneToOneAssociation(AggregationKind.Composite);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ownerEnd.QuerySqlIsStoredThroughOpposite(), Is.False);
                Assert.That(partEnd.QuerySqlIsStoredThroughOpposite(), Is.False);
                Assert.That(ownerEnd.QuerySqlIsStoredAtBothEnds(), Is.True);
                Assert.That(partEnd.QuerySqlIsStoredAtBothEnds(), Is.False);
                Assert.That(owner.QuerySqlColumnProperties(), Is.EqualTo([ownerEnd]));
                Assert.That(part.QuerySqlColumnProperties(), Is.EqualTo([partEnd]));
                Assert.That(ownerEnd.QuerySqlParameterName(), Is.EqualTo("owner_part"));
                Assert.That(partEnd.QuerySqlParameterName(), Is.EqualTo("part_owner"));
            }
        }

        [Test]
        public void Verify_that_a_non_composite_one_to_one_association_fails_generation_naming_the_association()
        {
            var (owner, part, ownerEnd, partEnd) = CreateOneToOneAssociation(AggregationKind.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => ownerEnd.QuerySqlIsStoredThroughOpposite(), Throws.InvalidOperationException.With.Message.Contains("'OwnerPart'"));
                Assert.That(() => partEnd.QuerySqlIsStoredThroughOpposite(), Throws.InvalidOperationException.With.Message.Contains("'OwnerPart'"));
                Assert.That(ownerEnd.QuerySqlIsStoredAtBothEnds(), Is.False);
                Assert.That(() => owner.QuerySqlColumnProperties(), Throws.InvalidOperationException);
                Assert.That(() => part.QuerySqlColumnProperties(), Throws.InvalidOperationException);
            }
        }

        [Test]
        public void Verify_that_the_both_ends_and_through_opposite_storage_queries_reject_a_null_property()
        {
            IProperty property = null;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => property.QuerySqlIsStoredThroughOpposite(), Throws.ArgumentNullException);
                Assert.That(() => property.QuerySqlIsStoredAtBothEnds(), Throws.ArgumentNullException);
            }
        }

        private static (Class Owner, Class Part, Property OwnerEnd, Property PartEnd) CreateOneToOneAssociation(AggregationKind ownerAggregation)
        {
            var owner = new Class { XmiId = "owner-class", Name = "Owner" };
            var part = new Class { XmiId = "part-class", Name = "Part" };
            var association = new Association { XmiId = "owner-part-association", Name = "OwnerPart" };
            var ownerEnd = new Property { XmiId = "owner-part", Name = "part", Type = part, Association = association, Aggregation = ownerAggregation };
            var partEnd = new Property { XmiId = "part-owner", Name = "owner", Type = owner, Association = association };

            foreach (var end in (Property[])[ownerEnd, partEnd])
            {
                end.LowerValue.Add(new LiteralInteger { Value = 1 });
                end.UpperValue.Add(new LiteralUnlimitedNatural { Value = "1" });
            }

            owner.OwnedAttribute.Add(ownerEnd);
            part.OwnedAttribute.Add(partEnd);
            association.MemberEnd.AddRange([ownerEnd, partEnd]);

            return (owner, part, ownerEnd, partEnd);
        }

        private IProperty QueryProperty(string className, string propertyName)
        {
            return this.classes.Single(umlClass => umlClass.Name == className)
                .OwnedAttribute.Single(property => property.Name == propertyName);
        }
    }
}
