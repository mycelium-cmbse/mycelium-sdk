// ------------------------------------------------------------------------------------------------
//  <copyright file="OpenApiCarterModuleGenerator.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.CodeGenerator.Generators.OpenApiHandleBarsGenerators
{
    using Microsoft.OpenApi;

    using Mycelium.SDK.CodeGenerator.Extensions;
    using Mycelium.SDK.CodeGenerator.HandleBarHelpers;

    /// <summary>
    /// Generates the Carter modules that register the routes of an OpenAPI document.
    /// </summary>
    /// <remarks>
    /// One module is generated per OpenAPI tag. Only the route registration is generated: each route is
    /// mapped onto a hand-written handler declared on a companion partial, so that handler signatures
    /// stay under the control of their author.
    /// </remarks>
    public sealed class OpenApiCarterModuleGenerator : HandleBarsGenerator
    {
        /// <summary>
        /// The registered Handlebars template name used for a ConcurrentServer Carter module.
        /// </summary>
        private const string ConcurrentServerModuleTemplateName = "carter-module-template";

        /// <summary>
        /// The registered Handlebars template name used for a FunctionalDataServer Carter module.
        /// </summary>
        private const string FunctionalDataServerModuleTemplateName = "functional-data-carter-module-template";

        /// <summary>
        /// The registered Handlebars partial template name holding the route registration shared by every target.
        /// </summary>
        private const string RoutesPartialTemplateName = "carter-module-routes-partial-template";

        /// <summary>
        /// The artifact name used in validation messages.
        /// </summary>
        private const string ArtifactName = "Carter module";

        /// <summary>
        /// Initializes a new instance of the <see cref="OpenApiCarterModuleGenerator"/> class.
        /// </summary>
        public OpenApiCarterModuleGenerator() : base("OpenApi")
        {
        }

        /// <summary>
        /// Generates a Carter module for every tag of an OpenAPI document.
        /// </summary>
        /// <param name="document">
        /// The OpenAPI document from which the routes are generated.
        /// </param>
        /// <param name="outputDirectory">
        /// The directory to which the generated modules are written.
        /// </param>
        /// <param name="target">
        /// The Fabric server whose modules are generated.
        /// </param>
        /// <returns>
        /// A task that represents the asynchronous generation operation.
        /// </returns>
        /// <remarks>
        /// The complete batch is rendered and validated before the output directory is created, so a
        /// document that cannot be generated leaves no partial output behind.
        /// </remarks>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="document"/> or <paramref name="outputDirectory"/> is
        /// <see langword="null" />.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the document lacks information required to generate a module, or when the batch
        /// would produce duplicate filenames.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Thrown when a tag or operation identifier cannot be represented as a legal C# identifier.
        /// </exception>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="target"/> is not a defined <see cref="CarterModuleTarget"/>.
        /// </exception>
        public async Task GenerateAsync(OpenApiDocument document, DirectoryInfo outputDirectory, CarterModuleTarget target)
        {
            ArgumentNullException.ThrowIfNull(document);
            ArgumentNullException.ThrowIfNull(outputDirectory);

            var templateName = QueryTemplateName(target);

            var generatedFiles = document.QueryOperationGroups()
                .Select(operations => this.RenderModule(operations, templateName))
                .OrderBy(generatedFile => generatedFile.FileName, StringComparer.Ordinal)
                .ToArray();

            ThrowIfDuplicateFileNames(generatedFiles, ArtifactName);

            await WriteAsync(generatedFiles, outputDirectory);
        }

        /// <summary>
        /// Generates one Carter module.
        /// </summary>
        /// <param name="outputDirectory">
        /// The directory to which the generated module is written.
        /// </param>
        /// <param name="operations">
        /// The operations of a single tag, keyed by that tag.
        /// </param>
        /// <param name="target">
        /// The Fabric server whose module is generated.
        /// </param>
        /// <returns>
        /// A task that represents the asynchronous generation operation. The task result contains the
        /// generated and formatted C# source.
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="outputDirectory"/> or <paramref name="operations"/> is
        /// <see langword="null" />.
        /// </exception>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="target"/> is not a defined <see cref="CarterModuleTarget"/>.
        /// </exception>
        public async Task<string> GenerateCarterModuleAsync(DirectoryInfo outputDirectory, IGrouping<string, SearchResult> operations, CarterModuleTarget target)
        {
            ArgumentNullException.ThrowIfNull(outputDirectory);
            ArgumentNullException.ThrowIfNull(operations);

            var generatedFile = this.RenderModule(operations, QueryTemplateName(target));

            await WriteAsync([generatedFile], outputDirectory);

            return generatedFile.Source;
        }

        /// <summary>
        /// Registers generator-specific helpers.
        /// </summary>
        /// <remarks>
        /// This method is invoked during base construction. Implementations
        /// must not depend on fields initialized by a derived constructor.
        /// </remarks>
        protected override void RegisterHelpers()
        {
            this.Handlebars.RegisterOpenApiTagHelper();
            this.Handlebars.RegisterOpenApiOperationHelper();
        }

        /// <summary>
        /// Registers generator-specific templates.
        /// </summary>
        /// <remarks>
        /// This method is invoked during base construction. Implementations
        /// must not depend on fields initialized by a derived constructor.
        /// </remarks>
        protected override void RegisterTemplates()
        {
            this.RegisterPartialTemplate(RoutesPartialTemplateName);
            this.RegisterTemplate(ConcurrentServerModuleTemplateName);
            this.RegisterTemplate(FunctionalDataServerModuleTemplateName);
        }

        /// <summary>
        /// Queries the name of the template that renders the modules of a target.
        /// </summary>
        /// <param name="target">
        /// The Fabric server whose modules are generated.
        /// </param>
        /// <returns>
        /// The registered template name.
        /// </returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="target"/> is not a defined <see cref="CarterModuleTarget"/>.
        /// </exception>
        private static string QueryTemplateName(CarterModuleTarget target)
        {
            return target switch
            {
                CarterModuleTarget.ConcurrentServer => ConcurrentServerModuleTemplateName,
                CarterModuleTarget.FunctionalDataServer => FunctionalDataServerModuleTemplateName,
                _ => throw new ArgumentOutOfRangeException(nameof(target), target, "The Carter module target is not supported.")
            };
        }

        /// <summary>
        /// Renders the Carter module of a single tag.
        /// </summary>
        /// <param name="operations">
        /// The operations of a single tag, keyed by that tag.
        /// </param>
        /// <param name="templateName">
        /// The registered name of the template that renders the module.
        /// </param>
        /// <returns>
        /// The generated filename and source.
        /// </returns>
        private GeneratedFile RenderModule(IGrouping<string, SearchResult> operations, string templateName)
        {
            var moduleName = operations.Key.QueryModuleName();
            var generatedCode = this.Templates[templateName](operations);

            generatedCode = this.CodeCleanup(generatedCode);

            return new GeneratedFile($"{moduleName}.cs", generatedCode);
        }
    }
}
