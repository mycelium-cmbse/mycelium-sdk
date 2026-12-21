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
    /// One module is generated per OpenAPI tag. For the ConcurrentServer only the route registration is
    /// generated: each route is mapped onto a hand-written handler declared on a companion partial. For the
    /// FunctionalDataServer the handler of every operation not marked internal is generated as well, and
    /// calls the operations interface generated for its tag, which Fabric implements by hand.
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
        /// The registered Handlebars template name used for a FunctionalDataServer operations interface.
        /// </summary>
        private const string FunctionalDataServerOperationsTemplateName = "functional-data-operations-interface-template";

        /// <summary>
        /// The registered Handlebars partial template name holding the route registration shared by every target.
        /// </summary>
        private const string RoutesPartialTemplateName = "carter-module-routes-partial-template";

        /// <summary>
        /// The registered Handlebars partial template name holding the type that binds the request body of a
        /// FunctionalDataServer handler.
        /// </summary>
        private const string HandlerBodyTypePartialTemplateName = "functional-data-handler-body-type-partial-template";

        /// <summary>
        /// The registered Handlebars partial template name holding the return type of a FunctionalDataServer
        /// operations interface member.
        /// </summary>
        private const string OperationsReturnTypePartialTemplateName = "functional-data-operations-return-type-partial-template";

        /// <summary>
        /// The registered Handlebars partial template name holding the parameter list of a FunctionalDataServer
        /// operations interface member.
        /// </summary>
        private const string OperationsParametersPartialTemplateName = "functional-data-operations-parameters-partial-template";

        /// <summary>
        /// The registered Handlebars partial template name holding the type of the request body parameter of
        /// a FunctionalDataServer operations interface member.
        /// </summary>
        private const string OperationsBodyTypePartialTemplateName = "functional-data-operations-body-type-partial-template";

        /// <summary>
        /// The registered Handlebars partial template name holding the reviewed table that maps a response
        /// schema onto its C# type, shared with the REST client.
        /// </summary>
        private const string MappedResponseTypePartialTemplateName = "mapped-response-type-partial-template";

        /// <summary>
        /// The artifact name used in validation messages.
        /// </summary>
        private const string ArtifactName = "Carter module";

        /// <summary>
        /// The identifiers that the FunctionalDataServer templates declare beside the parameters and the
        /// request body of an operation: the parameters <c>context</c>, <c>operations</c> and <c>logger</c>
        /// of a handler, the parameters <c>content</c> and <c>cancellationToken</c> of the lambda through
        /// which it calls its operation, and the parameter <c>cancellationToken</c> of an operations
        /// interface member.
        /// </summary>
        private static readonly string[] FunctionalDataServerFixedIdentifiers = ["context", "operations", "logger", "content", "cancellationToken"];

        /// <summary>
        /// Initializes a new instance of the <see cref="OpenApiCarterModuleGenerator"/> class.
        /// </summary>
        public OpenApiCarterModuleGenerator() : base("OpenApi")
        {
        }

        /// <summary>
        /// Generates a Carter module for every tag of an OpenAPI document and, for the FunctionalDataServer,
        /// an operations interface for every tag that owns an operation not marked internal.
        /// </summary>
        /// <param name="document">
        /// The OpenAPI document from which the routes are generated.
        /// </param>
        /// <param name="outputDirectory">
        /// The directory to which the generated modules and interfaces are written.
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
        /// Thrown when the document lacks information required to generate a module, when the batch would
        /// produce duplicate filenames, or, for the FunctionalDataServer, when an operation not marked
        /// internal takes a path parameter, a query parameter or a request body whose C# identifier is one
        /// that the generated handler or operations interface member declares itself or is shared by two of
        /// them, is a <c>PATCH</c> whose request body is a collection, or declares an error response under
        /// a key that is neither a single status code nor <c>default</c>.
        /// </exception>
        /// <exception cref="HandlebarsDotNet.HandlebarsException">
        /// Thrown when the handler or the operations interface member of an operation cannot be generated -
        /// it wraps the <see cref="InvalidOperationException" /> that names the operation - or when a
        /// response has no entry in the reviewed table of the template.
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
            var operationsInterfaceGroups = QueryOperationsInterfaceGroups(document, target);

            ThrowIfHandlerCannotBeGenerated(operationsInterfaceGroups.SelectMany(operations => operations));

            var generatedFiles = document.QueryOperationGroups()
                .Select(operations => this.RenderModule(operations, templateName))
                .Concat(operationsInterfaceGroups.Select(this.RenderOperationsInterface))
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
        /// <exception cref="InvalidOperationException">
        /// Thrown, for the FunctionalDataServer, when an operation not marked internal takes a path
        /// parameter, a query parameter or a request body whose C# identifier is one that the generated
        /// handler declares itself or is shared by two of them, is a <c>PATCH</c> whose request body is a
        /// collection, or declares an error response under a key that is neither a single status code nor
        /// <c>default</c>.
        /// </exception>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="target"/> is not a defined <see cref="CarterModuleTarget"/>.
        /// </exception>
        public async Task<string> GenerateCarterModuleAsync(DirectoryInfo outputDirectory, IGrouping<string, SearchResult> operations, CarterModuleTarget target)
        {
            ArgumentNullException.ThrowIfNull(outputDirectory);
            ArgumentNullException.ThrowIfNull(operations);

            var templateName = QueryTemplateName(target);

            ThrowIfHandlerCannotBeGenerated(QueryGeneratedHandlerOperations(operations, target));

            var generatedFile = this.RenderModule(operations, templateName);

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
            this.RegisterPartialTemplate(RoutesPartialTemplateName);
            this.RegisterPartialTemplate(HandlerBodyTypePartialTemplateName);
            this.RegisterPartialTemplate(MappedResponseTypePartialTemplateName);
            this.RegisterPartialTemplate(OperationsReturnTypePartialTemplateName);
            this.RegisterPartialTemplate(OperationsBodyTypePartialTemplateName);
            this.RegisterPartialTemplate(OperationsParametersPartialTemplateName);
            this.RegisterTemplate(ConcurrentServerModuleTemplateName);
            this.RegisterTemplate(FunctionalDataServerModuleTemplateName);
            this.RegisterTemplate(FunctionalDataServerOperationsTemplateName);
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
        /// Queries the operations from which the operations interfaces of a target are generated.
        /// </summary>
        /// <param name="document">
        /// The OpenAPI document from which the interfaces are generated.
        /// </param>
        /// <param name="target">
        /// The Fabric server whose modules are generated.
        /// </param>
        /// <returns>
        /// For the FunctionalDataServer, the operations not marked internal, grouped by tag; a tag that owns
        /// only internal operations yields no group, since their handlers are hand-written. For any other
        /// target, no group.
        /// </returns>
        private static IReadOnlyList<IGrouping<string, SearchResult>> QueryOperationsInterfaceGroups(OpenApiDocument document, CarterModuleTarget target)
        {
            return target switch
            {
                CarterModuleTarget.FunctionalDataServer => document.QueryClientOperationGroups(),
                _ => []
            };
        }

        /// <summary>
        /// Checks that the handler and the operations interface member of every operation can be generated
        /// as declared.
        /// </summary>
        /// <param name="operations">
        /// The operations whose handlers and operations interface members are generated.
        /// </param>
        /// <exception cref="InvalidOperationException">
        /// Thrown when an operation takes a path parameter, a query parameter or a request body whose C#
        /// identifier is one that the generated handler or operations interface member declares itself or
        /// is shared by two of them, when an operation is a <c>PATCH</c> whose request body is a
        /// collection, which has no patch binding, or when an operation declares an error response under a
        /// key that is neither a single status code nor <c>default</c>, which cannot be written as the
        /// status code of a response type.
        /// </exception>
        private static void ThrowIfHandlerCannotBeGenerated(IEnumerable<SearchResult> operations)
        {
            foreach (var operation in operations)
            {
                var parameterIdentifiers = operation.QueryParameterIdentifiers();

                if (parameterIdentifiers.FirstOrDefault(FunctionalDataServerFixedIdentifiers.Contains) is { } clashingIdentifier)
                {
                    throw new InvalidOperationException($"Operation '{operation.Operation?.OperationId}' ({operation.Describe()}) takes '{clashingIdentifier}', which clashes with a name that its generated handler or operations interface member declares.");
                }

                if (parameterIdentifiers.GroupBy(identifier => identifier, StringComparer.Ordinal).FirstOrDefault(identifiers => identifiers.Count() > 1) is { } duplicateIdentifiers)
                {
                    throw new InvalidOperationException($"Operation '{operation.Operation?.OperationId}' ({operation.Describe()}) takes '{duplicateIdentifiers.Key}' more than once among its parameters and request body.");
                }

                if (operation.QueryHasRequestBody() && operation.QueryIsPatch() && operation.QueryRequestBodyIsCollection())
                {
                    throw new InvalidOperationException($"Operation '{operation.Operation?.OperationId}' ({operation.Describe()}) is a PATCH whose request body is a collection, which cannot be bound as a patch.");
                }

                // Throws, naming the operation and the key, when an error response is declared under a key
                // that is not a single status code.
                _ = operation.QueryErrorStatusCodeValues();
            }
        }

        /// <summary>
        /// Queries the operations of a single tag whose handlers are generated for a target.
        /// </summary>
        /// <param name="operations">
        /// The operations of a single tag.
        /// </param>
        /// <param name="target">
        /// The Fabric server whose module is generated.
        /// </param>
        /// <returns>
        /// For the FunctionalDataServer, the operations not marked internal, since the handlers of the
        /// others are hand-written. For any other target, no operation.
        /// </returns>
        private static IEnumerable<SearchResult> QueryGeneratedHandlerOperations(IEnumerable<SearchResult> operations, CarterModuleTarget target)
        {
            return target switch
            {
                CarterModuleTarget.FunctionalDataServer => operations.Where(operation => !operation.QueryIsInternal()),
                _ => []
            };
        }

        /// <summary>
        /// Renders the operations interface of a single tag.
        /// </summary>
        /// <param name="operations">
        /// The operations of a single tag that are not marked internal, keyed by that tag.
        /// </param>
        /// <returns>
        /// The generated filename and source.
        /// </returns>
        private GeneratedFile RenderOperationsInterface(IGrouping<string, SearchResult> operations)
        {
            var interfaceName = operations.Key.QueryOperationsInterfaceName();
            var generatedCode = this.Templates[FunctionalDataServerOperationsTemplateName](operations);

            return new GeneratedFile($"{interfaceName}.cs", this.CodeCleanup(generatedCode));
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
