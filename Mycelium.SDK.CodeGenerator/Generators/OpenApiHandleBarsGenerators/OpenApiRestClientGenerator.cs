// ------------------------------------------------------------------------------------------------
//  <copyright file="OpenApiRestClientGenerator.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.CodeGenerator.Generators.OpenApiHandleBarsGenerators
{
    using HandlebarsDotNet.Helpers;

    using Microsoft.OpenApi;

    using Mycelium.SDK.CodeGenerator.Extensions;
    using Mycelium.SDK.CodeGenerator.HandleBarHelpers;

    /// <summary>
    /// Generates the REST client that calls the operations of an OpenAPI document.
    /// </summary>
    /// <remarks>
    /// One partial client class is generated per OpenAPI tag, together with the single interface that
    /// declares every client operation. Only the operations are generated: sending a request, checking its
    /// status and reading its body are hand-written once on the companion partial, so that a member the
    /// generated code relies on and that is missing is a compile error.
    /// </remarks>
    public sealed class OpenApiRestClientGenerator : HandleBarsGenerator
    {
        /// <summary>
        /// The registered Handlebars template name used for a partial client class.
        /// </summary>
        private const string ClientTemplateName = "rest-client-template";

        /// <summary>
        /// The registered Handlebars template name used for the client interface.
        /// </summary>
        private const string InterfaceTemplateName = "rest-client-interface-template";

        /// <summary>
        /// The registered Handlebars partial-template name used for the return type of a client method.
        /// </summary>
        private const string ReturnTypePartialTemplateName = "rest-client-return-type-partial-template";

        /// <summary>
        /// The registered Handlebars partial-template name holding the reviewed table that maps a response
        /// schema onto its C# type, shared with the FunctionalDataServer Carter modules.
        /// </summary>
        private const string MappedResponseTypePartialTemplateName = "mapped-response-type-partial-template";

        /// <summary>
        /// The registered Handlebars partial-template name used for the parameters of a client method.
        /// </summary>
        private const string ParametersPartialTemplateName = "rest-client-parameters-partial-template";

        /// <summary>
        /// The registered Handlebars partial-template name used for the XML documentation of a client method,
        /// shared by the interface and the client class so that both carry the complete documentation.
        /// </summary>
        private const string DocumentationPartialTemplateName = "rest-client-documentation-partial-template";

        /// <summary>
        /// The file name of the generated client interface.
        /// </summary>
        private const string InterfaceFileName = "IFunctionalDataServiceClient.cs";

        /// <summary>
        /// The artifact name used in validation messages.
        /// </summary>
        private const string ArtifactName = "REST client";

        /// <summary>
        /// Initializes a new instance of the <see cref="OpenApiRestClientGenerator"/> class.
        /// </summary>
        public OpenApiRestClientGenerator() : base("OpenApi")
        {
        }

        /// <summary>
        /// Generates the client interface and a partial client class for every tag of an OpenAPI document.
        /// </summary>
        /// <param name="document">
        /// The OpenAPI document from which the client is generated.
        /// </param>
        /// <param name="outputDirectory">
        /// The directory to which the generated client is written.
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
        /// Thrown when an operation carries no tag, or when the batch would produce duplicate filenames.
        /// </exception>
        /// <exception cref="HandlebarsDotNet.HandlebarsException">
        /// Thrown when an operation cannot be called by the client - it wraps the
        /// <see cref="InvalidOperationException" /> that names the operation - or when a response has no
        /// entry in the reviewed table of the template.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Thrown when a tag, operation or parameter name cannot be represented as a legal C# identifier.
        /// </exception>
        public async Task GenerateAsync(OpenApiDocument document, DirectoryInfo outputDirectory)
        {
            ArgumentNullException.ThrowIfNull(document);
            ArgumentNullException.ThrowIfNull(outputDirectory);

            var operationGroups = document.QueryClientOperationGroups();

            GeneratedFile[] generatedFiles =
            [
                ..operationGroups.Select(this.RenderClient),
                this.RenderInterface(operationGroups)
            ];

            generatedFiles = generatedFiles
                .OrderBy(generatedFile => generatedFile.FileName, StringComparer.Ordinal)
                .ToArray();

            ThrowIfDuplicateFileNames(generatedFiles, ArtifactName);

            await WriteAsync(generatedFiles, outputDirectory);
        }

        /// <summary>
        /// Generates the partial client class of one tag.
        /// </summary>
        /// <param name="outputDirectory">
        /// The directory to which the generated class is written.
        /// </param>
        /// <param name="operations">
        /// The client operations of a single tag, keyed by that tag.
        /// </param>
        /// <returns>
        /// A task that represents the asynchronous generation operation. The task result contains the
        /// generated and formatted C# source.
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="outputDirectory"/> or <paramref name="operations"/> is
        /// <see langword="null" />.
        /// </exception>
        public async Task<string> GenerateClientAsync(DirectoryInfo outputDirectory, IGrouping<string, SearchResult> operations)
        {
            ArgumentNullException.ThrowIfNull(outputDirectory);
            ArgumentNullException.ThrowIfNull(operations);

            var generatedFile = this.RenderClient(operations);

            await WriteAsync([generatedFile], outputDirectory);

            return generatedFile.Source;
        }

        /// <summary>
        /// Generates the client interface.
        /// </summary>
        /// <param name="outputDirectory">
        /// The directory to which the generated interface is written.
        /// </param>
        /// <param name="operationGroups">
        /// The client operations of every tag, grouped by tag.
        /// </param>
        /// <returns>
        /// A task that represents the asynchronous generation operation. The task result contains the
        /// generated and formatted C# source.
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="outputDirectory"/> or <paramref name="operationGroups"/> is
        /// <see langword="null" />.
        /// </exception>
        public async Task<string> GenerateInterfaceAsync(DirectoryInfo outputDirectory, IReadOnlyList<IGrouping<string, SearchResult>> operationGroups)
        {
            ArgumentNullException.ThrowIfNull(outputDirectory);
            ArgumentNullException.ThrowIfNull(operationGroups);

            var generatedFile = this.RenderInterface(operationGroups);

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
            HandlebarsHelpers.Register(this.Handlebars);

            this.Handlebars.RegisterOpenApiTagHelper();
            this.Handlebars.RegisterOpenApiOperationHelper();
            this.Handlebars.RegisterOpenApiParameterHelper();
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
            this.RegisterPartialTemplate(MappedResponseTypePartialTemplateName);
            this.RegisterPartialTemplate(ReturnTypePartialTemplateName);
            this.RegisterPartialTemplate(ParametersPartialTemplateName);
            this.RegisterPartialTemplate(DocumentationPartialTemplateName);
            this.RegisterTemplate(ClientTemplateName);
            this.RegisterTemplate(InterfaceTemplateName);
        }

        /// <summary>
        /// Renders the partial client class of a single tag.
        /// </summary>
        /// <param name="operations">
        /// The client operations of a single tag, keyed by that tag.
        /// </param>
        /// <returns>
        /// The generated filename and source.
        /// </returns>
        private GeneratedFile RenderClient(IGrouping<string, SearchResult> operations)
        {
            var fileName = operations.Key.QueryModuleName();
            var generatedCode = this.Templates[ClientTemplateName](operations);

            return new GeneratedFile($"{fileName}.cs", this.CodeCleanup(generatedCode));
        }

        /// <summary>
        /// Renders the client interface.
        /// </summary>
        /// <param name="operationGroups">
        /// The client operations of every tag, grouped by tag.
        /// </param>
        /// <returns>
        /// The generated filename and source.
        /// </returns>
        private GeneratedFile RenderInterface(IReadOnlyList<IGrouping<string, SearchResult>> operationGroups)
        {
            var generatedCode = this.Templates[InterfaceTemplateName](operationGroups);

            return new GeneratedFile(InterfaceFileName, this.CodeCleanup(generatedCode));
        }
    }
}
