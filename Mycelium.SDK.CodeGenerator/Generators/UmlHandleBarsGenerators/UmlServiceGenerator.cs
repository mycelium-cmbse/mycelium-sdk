// ------------------------------------------------------------------------------------------------
//  <copyright file="UmlServiceGenerator.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.CodeGenerator.Generators.UmlHandleBarsGenerators
{
    using Mycelium.SDK.CodeGenerator.Extensions;
    using Mycelium.SDK.CodeGenerator.HandleBarHelpers;

    using uml4net.StructuredClassifiers;
    using uml4net.xmi.Readers;

    /// <summary>
    /// Generates one Functional Data service per Fabric class, abstract classes included, following the UML generalizations down from the base
    /// service that Fabric hand-writes, the service provider that resolves the service of a concrete class kind or of an object by its exact
    /// DTO class, and the service registration that registers the service of each concrete class once under both of its interfaces.
    /// </summary>
    public sealed class UmlServiceGenerator : UmlHandleBarsGenerator
    {
        /// <summary>
        /// The registered template used for each service.
        /// </summary>
        private const string ServiceTemplateName = "service-uml-template";

        /// <summary>
        /// The registered template used for the service provider.
        /// </summary>
        private const string ServiceProviderTemplateName = "service-provider-uml-template";

        /// <summary>
        /// The filename of the service provider.
        /// </summary>
        private const string ServiceProviderFileName = "ThingServiceProvider.cs";

        /// <summary>
        /// The registered template used for the service registration.
        /// </summary>
        private const string ServiceRegistrationTemplateName = "service-registration-uml-template";

        /// <summary>
        /// The filename of the service registration.
        /// </summary>
        private const string ServiceRegistrationFileName = "ThingServiceCollectionExtensions.cs";

        /// <summary>
        /// Renders the complete batch of services, their provider and their registration and only then writes it to the output directory.
        /// </summary>
        /// <param name="xmiReaderResult">
        /// The parsed UML model from which the Fabric package is selected.
        /// </param>
        /// <param name="outputDirectory">
        /// The staging directory to which one <c>&lt;Class&gt;Service.cs</c> per class, <c>ThingServiceProvider.cs</c> and
        /// <c>ThingServiceCollectionExtensions.cs</c> are written.
        /// </param>
        /// <returns>
        /// A task representing the asynchronous generation operation.
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="xmiReaderResult" /> or <paramref name="outputDirectory" /> is <see langword="null" />.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the model does not contain exactly one Fabric package, when a class has more than one parent, when a required composite
        /// property has an abstract type, when a property whose identifiers a service collects is typed by a class that is not among the
        /// generated classes, or when an owner reference is typed by a class that is abstract or has subclasses; nothing is written in any case.
        /// </exception>
        public override async Task GenerateAsync(XmiReaderResult xmiReaderResult, DirectoryInfo outputDirectory)
        {
            ArgumentNullException.ThrowIfNull(xmiReaderResult);
            ArgumentNullException.ThrowIfNull(outputDirectory);

            var payload = CreateHandlebarsPayload(xmiReaderResult);

            var concreteClasses = QueryConcreteClasses(payload.Classes);

            var generatedFiles = payload.Classes
                .Select(umlClass => this.RenderService(umlClass, payload.Classes))
                .Append(this.RenderServiceProvider(concreteClasses))
                .Append(this.RenderServiceRegistration(concreteClasses))
                .OrderBy(generatedFile => generatedFile.FileName, StringComparer.Ordinal)
                .ToArray();

            await WriteAsync(generatedFiles, outputDirectory);
        }

        /// <summary>
        /// Registers the class, property, named-element and string helper groups used by the service, service provider and service registration
        /// templates.
        /// </summary>
        /// <remarks>
        /// This method is invoked during base construction. Implementations
        /// must not depend on fields initialized by a derived constructor.
        /// </remarks>
        protected override void RegisterHelpers()
        {
            uml4net.HandleBars.PropertyHelper.RegisterPropertyHelper(this.Handlebars);

            this.Handlebars.RegisterNamedElementHelper();
            this.Handlebars.RegisterDtoClassHelper();
            this.Handlebars.RegisterServiceClassHelper();
            this.Handlebars.RegisterJsonSerializerPropertyHelper();
            this.Handlebars.RegisterServicePropertyHelper();
        }

        /// <summary>
        /// Registers the templates used to render each service, the service provider and the service registration.
        /// </summary>
        /// <remarks>
        /// This method is invoked during base construction. Implementations
        /// must not depend on fields initialized by a derived constructor.
        /// </remarks>
        protected override void RegisterTemplates()
        {
            this.RegisterTemplate(ServiceTemplateName);
            this.RegisterTemplate(ServiceProviderTemplateName);
            this.RegisterTemplate(ServiceRegistrationTemplateName);
        }

        /// <summary>
        /// Renders the service of one class without writing it, after checking that the class has at most one parent, that no required part
        /// the class declares has an abstract type, that every property whose identifiers the service collects is typed by a generated class and
        /// that every owner reference is typed by a concrete class without subclasses.
        /// </summary>
        /// <param name="umlClass">
        /// The UML class whose service is rendered: generic for a class that is abstract or has subclasses, followed for a concrete class with
        /// subclasses by the service of its own objects, and serving the objects of a concrete class without subclasses otherwise.
        /// </param>
        /// <param name="generatedClasses">
        /// The classes of the batch, which are the only class kinds Fabric can read identifiers of.
        /// </param>
        /// <returns>
        /// The <c>&lt;Class&gt;Service.cs</c> filename and its formatted source.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the class has more than one parent, when a required composite property of the class has an abstract type, when a
        /// property whose identifiers the service collects is typed by a class that is not among <paramref name="generatedClasses" />, or when an
        /// owner reference of the class is typed by a class that is abstract or has subclasses.
        /// </exception>
        private GeneratedFile RenderService(IClass umlClass, IReadOnlyCollection<IClass> generatedClasses)
        {
            var parents = umlClass.QueryGeneralizations();

            if (parents.Count > 1)
            {
                throw new InvalidOperationException(
                    $"Class '{umlClass.Name}' has more than one parent ({string.Join(", ", parents.Select(parent => $"'{parent.Name}'"))}), so its service cannot derive from the service of its parent.");
            }

            _ = umlClass.QueryRequiredPartProperties();

            var propertyOfUngeneratedType = umlClass.QueryOwnerReferenceProperties()
                .Concat(umlClass.QueryPartProperties())
                .Concat(umlClass.QueryNonCompositionReferenceProperties())
                .FirstOrDefault(property => property.Type is IClass propertyClass && !generatedClasses.Contains(propertyClass));

            if (propertyOfUngeneratedType != null)
            {
                throw new InvalidOperationException(
                    $"Property '{propertyOfUngeneratedType.Describe()}' is typed by class '{propertyOfUngeneratedType.Type.Name}', which is not among the generated classes, so Fabric has no DAO for the class kind its identifiers are collected under.");
            }

            var ownerReferenceOfGenericType = umlClass.QueryOwnerReferenceProperties()
                .FirstOrDefault(property => property.Type is IClass ownerClass && ownerClass.QueryIsAbstractOrHasSubclasses());

            if (ownerReferenceOfGenericType != null)
            {
                throw new InvalidOperationException(
                    $"Property '{ownerReferenceOfGenericType.Describe()}' is an owner reference typed by class '{ownerReferenceOfGenericType.Type.Name}', which is abstract or has " +
                    "subclasses, so the owner step, which resolves the service of the owner from that one class, could not read an owner of a subclass.");
            }

            var generatedCode = this.CodeCleanup(this.Templates[ServiceTemplateName](umlClass));

            return new GeneratedFile($"{umlClass.Name}Service.cs", generatedCode);
        }

        /// <summary>
        /// Renders the service provider over every concrete class without writing it.
        /// </summary>
        /// <param name="concreteClasses">
        /// The concrete UML classes, in ordinal name order, whose services the provider resolves.
        /// </param>
        /// <returns>
        /// The <c>ThingServiceProvider.cs</c> filename and its formatted source.
        /// </returns>
        private GeneratedFile RenderServiceProvider(IReadOnlyCollection<IClass> concreteClasses)
        {
            var generatedCode = this.CodeCleanup(this.Templates[ServiceProviderTemplateName](concreteClasses));

            return new GeneratedFile(ServiceProviderFileName, generatedCode);
        }

        /// <summary>
        /// Renders the service registration over every concrete class without writing it.
        /// </summary>
        /// <param name="concreteClasses">
        /// The concrete UML classes, in ordinal name order, whose services the registration registers.
        /// </param>
        /// <returns>
        /// The <c>ThingServiceCollectionExtensions.cs</c> filename and its formatted source.
        /// </returns>
        private GeneratedFile RenderServiceRegistration(IReadOnlyCollection<IClass> concreteClasses)
        {
            var generatedCode = this.CodeCleanup(this.Templates[ServiceRegistrationTemplateName](concreteClasses));

            return new GeneratedFile(ServiceRegistrationFileName, generatedCode);
        }
    }
}
