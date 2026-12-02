// ------------------------------------------------------------------------------------------------
//  <copyright file="ClassHelperTestFixture.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.CodeGenerator.Tests.HandleBarHelpers
{
    using HandlebarsDotNet;
    using HandlebarsDotNet.Helpers;

    using Mycelium.SDK.CodeGenerator.HandleBarHelpers;
    using Mycelium.SDK.CodeGenerator.Tests.Generators.UmlHandleBarsGenerators;

    using uml4net.Classification;
    using uml4net.StructuredClassifiers;

    [TestFixture]
    public class ClassHelperTestFixture
    {
        private IClass[] classes = [];
        private IHandlebars pocoHandlebars;

        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            var result = GeneratorSetupFixture.ReadFunctionalData();
            var functionalData = GeneratorSetupFixture.QueryFunctionalDataPackage(result);

            this.classes = functionalData.PackagedElement
                .OfType<IClass>()
                .ToArray();

            this.pocoHandlebars = Handlebars.CreateSharedEnvironment();
            HandlebarsHelpers.Register(this.pocoHandlebars);
            this.pocoHandlebars.RegisterPocoClassHelper();
        }

        [Test]
        public void Verify_that_Dto_and_Poco_class_helpers_can_be_registered_independently()
        {
            var dtoHandlebars = Handlebars.CreateSharedEnvironment();
            HandlebarsHelpers.Register(dtoHandlebars);
            dtoHandlebars.RegisterDtoClassHelper();

            var dtoTemplate = dtoHandlebars.Compile("{{ #Class.WriteDtoInterfaceIdentifier this }}");
            var pocoTemplate = this.pocoHandlebars.Compile("{{ #Class.WritePocoInterfaceIdentifier this }}");

            var projectMember = this.QueryClass("ProjectMember");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(dtoTemplate(projectMember), Is.EqualTo("IProjectMember"));
                Assert.That(pocoTemplate(projectMember), Is.EqualTo("IProjectMember"));
            }
        }

        [Test]
        public void Verify_that_Poco_class_helpers_reject_multiple_arguments()
        {
            var template = this.pocoHandlebars.Compile("{{ #Class.WritePocoInterfaceIdentifier this this }}");

            Assert.That(() => template(new object()), Throws.TypeOf<HandlebarsException>()
                .With.Message.EqualTo("{{Class.WritePocoInterfaceIdentifier}} requires exactly one argument."));
        }

        [Test]
        public void Verify_that_Poco_class_helpers_require_an_IClass_argument()
        {
            var template = this.pocoHandlebars.Compile("{{ #Class.WritePocoInterfaceIdentifier this }}");

            Assert.That(() => template(new object()), Throws.TypeOf<HandlebarsException>()
                .With.Message.EqualTo("{{Class.WritePocoInterfaceIdentifier}} requires an IClass argument."));
        }

        [Test]
        public void Verify_that_Poco_identifier_helpers_write_identifiers_and_direct_generalizations()
        {
            var template = this.pocoHandlebars.Compile("{{ #Class.WritePocoInterfaceIdentifier this }}{{ #Class.WritePocoInterfaceGeneralizations this }}");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(template(this.QueryClass("ProjectMember")), Is.EqualTo("IProjectMember : IAuditableThing"));
                Assert.That(template(this.QueryClass("Thing")), Is.EqualTo("IThing"));
            }
        }

        [Test]
        public void Verify_that_Poco_property_helpers_expose_the_FunctionalData_contract()
        {
            var projectMember = this.QueryClass("ProjectMember");

            var template = this.pocoHandlebars.Compile(
                "{{ #each (Class.QueryPocoInterfaceProperties this) as | property | }}" +
                "{{ property.Name }};" +
                "{{ /each }}|" +
                "{{ #each (Class.QueryPocoImplementationProperties this) as | property | }}" +
                "{{ property.Name }};" +
                "{{ /each }}");

            var result = template(projectMember);

            Assert.That(result, Is.EqualTo(
                    "activeOwnership;isOutsideCollaborator;owningProject;owns;role;user;|" +
                    "id;activeOwnership;createdBy;createdOn;isOutsideCollaborator;" +
                    "owningProject;owns;role;updatedBy;updatedOn;user;"));
        }

        [Test]
        public void Verify_that_RegisterPocoClassHelper_rejects_a_null_environment()
        {
            IHandlebars handlebars = null;

            Assert.That(() => handlebars.RegisterPocoClassHelper(), Throws.ArgumentNullException);
        }

        [Test]
        public void VerifyThatValidatorShapeUsesSubclassPresenceAndPreservesAbstractLeaves()
        {
            var parent = new Class { XmiId = "parent", Name = "Parent" };
            var child = new Class { XmiId = "child", Name = "Child" };
            var abstractLeaf = new Class { XmiId = "abstract-leaf", Name = "AbstractLeaf", IsAbstract = true };
            child.Generalization.Add(new Generalization { XmiId = "child-parent", Specific = child, General = parent });

            var handlebars = Handlebars.CreateSharedEnvironment();
            handlebars.RegisterDtoValidatorClassHelper([parent, child, abstractLeaf]);

            var template = handlebars.Compile("{{ #if (#Class.QueryIsGenericDtoValidator this) }}generic{{ else }}concrete{{ /if }}:{{ #Class.WriteDtoValidatorBaseClass this }}");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(template(parent), Is.EqualTo("generic:AbstractValidator<T>"));
                Assert.That(template(child), Is.EqualTo("concrete:ParentValidator<Mycelium.SDK.DTO.IChild>"));
                Assert.That(template(abstractLeaf), Is.EqualTo("generic:AbstractValidator<T>"));
            }

            handlebars.RegisterDtoValidatorClassHelper([parent]);

            Assert.That(template(parent), Is.EqualTo("concrete:AbstractValidator<Mycelium.SDK.DTO.IParent>"));
        }

        private IClass QueryClass(string className) => this.classes.Single(umlClass => umlClass.Name == className);
    }
}
