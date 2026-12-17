// ------------------------------------------------------------------------------------------------
//  <copyright file="UmlRepositoryGenerator.cs" company="Starion Group S.A.">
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

    using uml4net.Extensions;
    using uml4net.StructuredClassifiers;
    using uml4net.xmi.Readers;

    /// <summary>
    /// Generates one Functional Data repository per Fabric class that has subclasses, an abstract class or a concrete class with at least one
    /// subclass in the model, which reads the objects of the concrete classes of its subtree through their data access objects, and the
    /// repository provider that resolves the repository of such a class kind and holds the class kinds of its concrete subtree. A concrete
    /// class without subclasses is read through its own data access object and gets no repository.
    /// </summary>
    public sealed class UmlRepositoryGenerator : UmlHandleBarsGenerator
    {
        /// <summary>
        /// The registered template used for each repository.
        /// </summary>
        private const string RepositoryTemplateName = "repository-uml-template";

        /// <summary>
        /// The registered template used for the repository provider.
        /// </summary>
        private const string RepositoryProviderTemplateName = "repository-provider-uml-template";

        /// <summary>
        /// The filename of the repository provider.
        /// </summary>
        private const string RepositoryProviderFileName = "RepositoryProvider.cs";

        /// <summary>
        /// Renders the complete batch of repositories and their provider and only then writes it to the output directory.
        /// </summary>
        /// <param name="xmiReaderResult">
        /// The parsed UML model from which the Fabric package is selected.
        /// </param>
        /// <param name="outputDirectory">
        /// The staging directory to which one <c>&lt;Class&gt;TypeRepository.cs</c> per class that has subclasses and <c>RepositoryProvider.cs</c>
        /// are written.
        /// </param>
        /// <returns>
        /// A task representing the asynchronous generation operation.
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="xmiReaderResult" /> or <paramref name="outputDirectory" /> is <see langword="null" />.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the model does not contain exactly one Fabric package, when an abstract class has no concrete class in its subtree, or
        /// when a class of a subtree is not among the generated classes; nothing is written in any of these cases.
        /// </exception>
        public override async Task GenerateAsync(XmiReaderResult xmiReaderResult, DirectoryInfo outputDirectory)
        {
            ArgumentNullException.ThrowIfNull(xmiReaderResult);
            ArgumentNullException.ThrowIfNull(outputDirectory);

            var payload = CreateHandlebarsPayload(xmiReaderResult);

            var repositoryClasses = payload.Classes
                .Where(umlClass => umlClass.IsAbstract || umlClass.QueryAllDescendantSpecializations().Count > 0)
                .ToArray();

            var generatedFiles = repositoryClasses
                .Select(umlClass => this.RenderRepository(umlClass, payload.Classes))
                .Append(this.RenderRepositoryProvider(repositoryClasses))
                .OrderBy(generatedFile => generatedFile.FileName, StringComparer.Ordinal)
                .ToArray();

            await WriteAsync(generatedFiles, outputDirectory);
        }

        /// <summary>
        /// Registers the class, named-element and string helper groups used by the repository and repository provider templates.
        /// </summary>
        /// <remarks>
        /// This method is invoked during base construction. Implementations
        /// must not depend on fields initialized by a derived constructor.
        /// </remarks>
        protected override void RegisterHelpers()
        {
            uml4net.HandleBars.StringHelper.RegisterStringHelper(this.Handlebars);

            this.Handlebars.RegisterNamedElementHelper();
            this.Handlebars.RegisterDtoClassHelper();
        }

        /// <summary>
        /// Registers the templates used to render each repository and the repository provider.
        /// </summary>
        /// <remarks>
        /// This method is invoked during base construction. Implementations
        /// must not depend on fields initialized by a derived constructor.
        /// </remarks>
        protected override void RegisterTemplates()
        {
            this.RegisterTemplate(RepositoryTemplateName);
            this.RegisterTemplate(RepositoryProviderTemplateName);
        }

        /// <summary>
        /// Renders the repository of one class that has subclasses without writing it, after checking that its subtree has a concrete class
        /// and that every class of its subtree is generated.
        /// </summary>
        /// <param name="umlClass">
        /// The UML class whose repository is rendered: an abstract class or a concrete class with subclasses.
        /// </param>
        /// <param name="generatedClasses">
        /// The classes of the batch, which are the only classes that get a DAO.
        /// </param>
        /// <returns>
        /// The <c>&lt;Class&gt;TypeRepository.cs</c> filename and its formatted source.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when no concrete class belongs to the subtree of <paramref name="umlClass" />, so that its repository would read nothing, or
        /// when a class of that subtree is not among <paramref name="generatedClasses" />, so that its DAO is not generated.
        /// </exception>
        private GeneratedFile RenderRepository(IClass umlClass, IReadOnlyCollection<IClass> generatedClasses)
        {
            var subtreeClasses = umlClass.QueryConcreteSubtreeClasses();

            if (subtreeClasses.Count == 0)
            {
                throw new InvalidOperationException(
                    $"Class '{umlClass.Name}' has no concrete class in its subtree, so its repository would read nothing.");
            }

            var classWithoutDao = subtreeClasses.FirstOrDefault(subtreeClass => !generatedClasses.Contains(subtreeClass));

            if (classWithoutDao != null)
            {
                throw new InvalidOperationException(
                    $"Class '{classWithoutDao.Name}' of the subtree of class '{umlClass.Name}' is not among the generated classes, so its DAO is not generated.");
            }

            var generatedCode = this.CodeCleanup(this.Templates[RepositoryTemplateName](umlClass));

            return new GeneratedFile($"{umlClass.Name}TypeRepository.cs", generatedCode);
        }

        /// <summary>
        /// Renders the repository provider over every class that has subclasses without writing it.
        /// </summary>
        /// <param name="classes">
        /// The UML classes that have subclasses, in ordinal name order, whose repositories and concrete subtree class kinds the provider holds.
        /// </param>
        /// <returns>
        /// The <c>RepositoryProvider.cs</c> filename and its formatted source.
        /// </returns>
        private GeneratedFile RenderRepositoryProvider(IReadOnlyCollection<IClass> classes)
        {
            var generatedCode = this.CodeCleanup(this.Templates[RepositoryProviderTemplateName](classes));

            return new GeneratedFile(RepositoryProviderFileName, generatedCode);
        }
    }
}
