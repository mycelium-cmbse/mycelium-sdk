# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

Mycelium.SDK is the .NET software development toolkit for the Mycelium platform. It currently ships the **FunctionalData** domain model — the organizations, projects, members, ownerships, reviews and policies that make up a Mycelium workspace — as generated DTOs, POCOs and enumerations. Current version: 0.0.1. The package is published to NuGet as `Mycelium.SDK`.

## Build & Test Commands

```bash
# Restore and build the entire solution
dotnet restore Mycelium.SDK.sln
dotnet build Mycelium.SDK.sln

# Run all tests
dotnet test Mycelium.SDK.sln

# Run tests for a specific project
dotnet test Mycelium.SDK.CodeGenerator.Tests/Mycelium.SDK.CodeGenerator.Tests.csproj
dotnet test Mycelium.SDK.Tests/Mycelium.SDK.Tests.csproj

# Run a single fixture by name
dotnet test Mycelium.SDK.CodeGenerator.Tests/Mycelium.SDK.CodeGenerator.Tests.csproj --filter "FullyQualifiedName~UmlDtoGeneratorTestFixture"

# Run with coverage (as CI does)
dotnet-coverage collect "dotnet test Mycelium.SDK.sln --no-build" -f xml -o coverage.xml
```

Test framework: **NUnit 4**. Test classes use `[TestFixture]` and `[Test]` attributes.

**When writing or modifying unit tests** in **any** `*.Tests/` project — the two that exist today or one added later: read `TESTING.md` at the repo root for the conventions (`VerifyThat…` naming, `Assert.That` everywhere, `Assert.EnterMultipleScope` for consecutive asserts, failure-path coverage, the four-tier verification model for generated output, and the baseline for a new test project).

## Architecture

### Code Generation

- Favour duplicated code in code generation so that generated members are **statically defined** and dispatched at compile time, rather than resolved through reflection. Repetition in generated output is acceptable when it buys that performance.
- Code generation is done by processing a UML model and rendering Handlebars templates.
- **Use the existing data model; create as few intermediate objects as possible.** Pass the uml4net element itself (`IClass`, `IProperty`, `IPackage`, …) to the template and read its own features there (`{{ this.Name }}`, `QualifiedName`, `IsAbstract`, `Generalization`, …). uml4net and `uml4net.HandleBars` already cover most queries and type mappings (`QueryCSharpTypeName`, `QueryPackages`, …), so check them before writing anything. Do not introduce a payload, view-model or wrapper type, or a pipeline-specific helper object, to carry what the model already exposes. When a computation is genuinely missing, add it as an extension on the uml4net type in `Extensions/` and expose it through the general helper for that type (`NamedElement.*`, `Class.*`, `Property.*`), never through a new helper dedicated to one pipeline.
- **Extension methods are grouped by the type they extend: one file per extended type.** Every `extension(IPackage …)` member lives in `Extensions/PackageExtensions.cs`, every `extension(IClass …)` member in `Extensions/ClassExtensions.cs`, and so on. Never create a file named after a pipeline or a concept (`CoreElementExtensions`, `Pim*Extensions`) that mixes several extended types.

### Code Generation Pipeline

Most code in `Mycelium.SDK/` is **auto-generated** — files carrying the banner

```
// --------THIS IS AN AUTOMATICALLY GENERATED FILE. ANY MANUAL CHANGES WILL BE OVERWRITTEN!--------
```

must never be edited directly. Change the **template or the helper** instead — not the model, which is read-only (see below).

The pipeline:

1. **Input** (read-only): `mycelium-fabric.xmi` from `Mycelium.Model.Fabric` 0.5.0 is the source of truth for SDK generation. Its `Fabric` package uses `mycelium-commonprimitives.xmi` from the package's `Mycelium.Model.CommonPrimitives` 0.5.0 dependency. The export also applies the stereotypes of the `Mycelium` UML profile, which carry generation semantics; see "Mycelium profile rules" below. The generator project copies both files unchanged into build/test output `Resources/` using the package-exported MSBuild paths. Standard UML primitives resolve offline through UML4Net's embedded resource. The approved custom DataTypes map `UUID` to `Guid`, `URI` to `Uri`, and retain `DateTime` and `Dictionary<string,string>`; code generation and documentation use the same UML4Net C# mappings. Runtime projects do not depend on these model packages.
2. **Generator**: `Mycelium.SDK.CodeGenerator` reads the XMI via `uml4net.xmi` (with the Enterprise Architect extender) and renders Handlebars templates from `Mycelium.SDK.CodeGenerator/Templates/Uml/*.hbs`.
3. **Output**: `Mycelium.SDK/AutoGenDTO/`, `Mycelium.SDK/AutoGenPOCO/`, `Mycelium.SDK/AutoGenEnum/`.

There are five independent pipelines: this UML one, the OpenAPI one (Carter modules and operations interfaces), the Functional Data REST client one, the PIM one (Fabric service and repository interfaces) and the Core one (Fabric core-data service provider and element DAOs). The Carter, PIM and Core pipelines target the `mycelium-fabric` repository and generate nothing into `Mycelium.SDK/`; the REST client is generated into `Mycelium.SDK.REST/` in this repository.

Generator classes in `Mycelium.SDK.CodeGenerator/Generators/UmlHandleBarsGenerators/`:

| Generator | Output | Batch entry point | Single-artifact entry points |
|---|---|---|---|
| `UmlDtoGenerator` | `Mycelium.SDK/AutoGenDTO/` | `GenerateAsync` | `GenerateDataTransferObjectInterfaceAsync`, `GenerateDataTransferObjectClassAsync` |
| `UmlPocoGenerator` | `Mycelium.SDK/AutoGenPOCO/` | `GenerateAsync` | `GeneratePocoInterfaceAsync`, `GeneratePocoClassAsync` |
| `UmlEnumGenerator` | `Mycelium.SDK/AutoGenEnum/` | `GenerateAsync` | `GenerateEnumerationAsync` |

They sit on the shared bases `UmlClassHandleBarsGenerator` → `UmlHandleBarsGenerator` → `Generator`. Supporting code: Handlebars helpers in `Mycelium.SDK.CodeGenerator/HandleBarHelpers/`, UML queries in `Mycelium.SDK.CodeGenerator/Extensions/`.

Production XMI loading is centralised in `Mycelium.SDK.CodeGenerator/Extensions/XmiReadingExtensions.cs`. Tests delegate to it through `Mycelium.SDK.CodeGenerator.Tests/Generators/UmlHandleBarsGenerators/GeneratorSetupFixture.cs` (`ResourcesDirectory`, `ReadFunctionalData()`, `QueryFunctionalDataPackage()`). Those test helper names are retained while their input is the packaged Fabric model. Reuse the canonical loading path rather than constructing another reader with independent settings or path maps.

**Every model under `Resources/` is read through one pair of extension methods.** `Extensions/XmiReadingExtensions.cs` provides `DirectoryInfo.ReadModel(fileName, useStrictReading)` and `XmiReaderResult.QueryPackage(packageName)`; the file and package names are constants in `Extensions/XmiResources.cs`. Strict reading is the only setting that varies between pipelines, so a new model is one call, not a new loader class. The Enterprise Architect extender is applied unconditionally — it activates only on EA extension content, and the PIM goldens are byte-identical with it in place.

### Mycelium profile rules

The Fabric export applies the `Mycelium` UML profile inside `mycelium-fabric.xmi`. Its stereotypes and tagged value are read through the queries in `Mycelium.SDK.CodeGenerator/Extensions/PropertyExtension.cs` and `Extensions/ClassExtensions.cs`; their names are constants in `Extensions/XmiResources.cs`. No class or property name is written in a generator, helper or template.

- **«index»** (`QueryIsIndexed`) marks a single non-reference property that gets a value-search index in the generated SQL schema: a partial expression index on the root table's JSON document. «index» on a reference or a collection fails generation.
- **Uniqueness invariants.** An «index» property is uniquely indexed when its declaring class owns an OCL invariant of the form `<Class>.allInstances()->isUnique(v | v.<property>)` or, with the implicit iterator, `<Class>.allInstances()->isUnique(<property>)`. The invariant may span several lines; it is matched as text, and no OCL is parsed or evaluated. A uniquely indexed property gets a deferrable `EXCLUDE` constraint instead of the index, so uniqueness is checked at commit. **Every invariant containing both `allInstances()` and `isUnique` must resolve to an «index» property declared by its class**; otherwise generation throws `InvalidOperationException` naming the constraint (`QueryUniquelyIndexedProperties`). It is never silently downgraded to a plain index or dropped. Other invariants, including `self.<collection>->isUnique(...)`, are not translated.
- **«managed»** (`QueryIsManaged`) marks a property whose value the server sets. It receives no generated data-validation rule. DTO, POCO, JSON and MessagePack output do not change for it.
- **`onAction`** is the tagged value of «managed» that states when the server assigns the value: `OnCreate`, `OnUpdate` or both, comma-separated. It is exported only in Enterprise Architect's `xmi:Extension` block. Any other value fails generation. A managed property without `onAction` is set by Fabric's business logic and gets no generated assignment.
- **`onAction` drives assignment in generated code, never in hand-written code.** The type of the property decides the value:
  - a single reference receives the acting user's identifier, through the `AssignManagedValuesOnCreate` / `AssignManagedValuesOnUpdate` overrides of the generated services, which Fabric's hand-written `ThingChangeProcessor` calls through the service of each class. The DAOs assign no reference;
  - a single `DateTime` receives the transaction time, written by the generated DAO statements through the generated schema function `fabric.now_utc()`, which returns UTC text ending in `Z`. An update keeps the stored value of a property assigned on creation only. The statements return the stored managed values, the update also the reference assigned on creation only (`created_by`), and the generated `ApplyStoredManagedValuesOnCreate` / `ApplyStoredManagedValuesOnUpdate` overrides apply them to the DTO passed in, each read by the type and the multiplicity of its property;
  - a collection or any other type fails generation, naming the property.
- **Required parts.** A composite property with a lower bound of at least one is a required part. When a create request lacks it, the generated service creates it (`CreateRequiredParts`), but only if every required value of the part's type has a source: the identifier, a «managed» value, a modeled default value, a Boolean value, a single enumeration value, the reference back to the owner, or a required part the server itself creates. A created part receives a new identifier, its reference back to the owner and its modeled default values; every other property keeps its C# default. No value is chosen when the model gives none.
- **A part left to the request.** When a required value of the part has no source (`Organization.involvedUser`, whose part needs a `user`), the service creates nothing and generation succeeds; the owner's validator rejects a request without the part. A required part of abstract type fails generation, naming the property.
- **`RequiresOwner`** is `true` in the service of the first class of a chain that a required composite ownership has as its part type. The rule is the schema's mandatory-owner check, written once as `QueryCompositeOwnership` in `Extensions/PropertyExtension.cs` and used by both `SqlSchemaHelper` and `QueryRequiresOwner`.
- **Services follow the class hierarchy.** Every class gets a service: a generic `<Class>Service<TThing>` when it is abstract or has subclasses and, for a concrete class with subclasses, also `<Class>Service : <Class>Service<I<Class>>, I<Class>Service` (`Class.QueryIsGenericService` and `Class.WriteServiceBaseClass` in `HandleBarHelpers/ClassHelper.cs`). The service and repository generators take that rule from `QueryIsAbstractOrHasSubclasses` in `Extensions/ClassExtensions.cs`. Each derives from its parent's generic service, or from Fabric's `ServiceBase<…>`, and its constructor passes the DAO, the validator, Fabric's `IThingChangeProcessor` and the logger to its base. A class with more than one parent fails generation.
- **A service covers what its class declares.** Only a concrete service overrides `ClassKind`, with the modeled class name. The `Collect…Ids`, `CreateRequiredParts` and managed-value overrides cover only the properties their class declares and call `base`. `Collect…Ids` keys each identifier by the modeled name of the property's type (`idsByClassKind.AddId("User", id)`); a collected property typed by a class outside the generated classes fails generation, naming the property. A class that declares owner references also overrides `ValidateOwnersAsync`, the owner step: it compares the owner property the object holds with the last identifier of the chain, reads that owner through the service of its class, resolved when the step runs with `thingServiceProvider.Resolve("<Class>")`, and lets that service validate the rest of the chain. It calls `base` only when the object holds none of those references. An owner reference typed by a class that is abstract or has subclasses fails generation, naming the property.
- **`ThingServiceProvider`** resolves the service of a concrete class as `IThingService<I<Class>>` through two static maps: by class kind, and by exact DTO class (`typeof(<Class>)`) for a request object. **`ThingServiceCollectionExtensions`** registers each concrete service once, as scoped, and its `I<Class>Service` and `IThingService<I<Class>>` through factories that return that instance. Services and service interfaces share the staging folder `_Mycelium.Fabric.AutoGenServices` and the goldens `Expected/UML/AutoGenServices/`.

### Relational storage of associations

The generated SQL schema decides where each association is stored from the model (`QuerySqlIsStoredThroughOpposite` and `QuerySqlIsStoredAtBothEnds` in `Extensions/PropertyExtension.cs`):

- A collection whose opposite is a navigable single-valued reference gets no link table: the opposite's column stores it. Such a collection has no DAO parameter; its DAO reads it back from the opposite column. After the writes of a request, the DAO also puts the stored list back into each DTO written, through the generated `ReadOppositeCollectionsSql` and `ApplyOppositeCollections`, so that a write never returns a list the data store does not hold.
- A one-to-one composition (`FunctionalProject.policy`, `Organization.policy`) is stored at both ends, tied together by the database so the copies cannot disagree:
  - the part keeps its owner column with its foreign key, `ON DELETE CASCADE` and deferrable `UNIQUE`, and declares a non-deferrable `UNIQUE (<owner column>, id)` in its `CREATE TABLE` — PostgreSQL refuses a foreign key pointing at a deferrable key;
  - the owner's column is `NOT NULL` when the modeled lower bound is at least one, with the composite foreign key `(id, <owner end column>)` → `(<part owner column>, id)`, `ON DELETE NO ACTION DEFERRABLE INITIALLY DEFERRED`, so owner and part can be inserted in either order and the owner's lower bound is enforced at commit;
  - ownership triggers stay on the part's owner column only, so a part is never counted as having two owners;
  - both DAOs write and read their own column; the consumer sets both ends in one transaction and deletes a replaced part explicitly.
- An association with two single-valued ends that is not a composition fails generation, naming the association, because nothing in the model decides which end stores it.

### Type repositories (Fabric persistence)

`UmlRepositoryGenerator` generates, for Fabric's FunctionalDataServer, a repository that reads the objects of a class that has subclasses through the DAOs of the concrete classes of its subtree, and the provider that resolves those repositories by class kind.

- **Only a class that has subclasses gets a repository**: an abstract class, or a concrete class with at least one subclass in the model. A repository aggregates; it is not a wrapper around a DAO. A concrete class without subclasses is read through its own DAO and gets no repository. Each `<Class>TypeRepository` reads only: `ReadThingsByIdsAsync` is its one operation, and creating, updating and deleting stay with the DAOs and the services.
- **The subtree is computed from the model** by `QueryConcreteSubtreeClasses()` in `Extensions/ClassExtensions.cs`, exposed as `Class.QueryConcreteSubtreeClasses`: every concrete class anywhere in the model that descends from the class and inherits the `Thing` class of the Fabric package (`IsSubclassOfThing()`, constants in `Extensions/XmiResources.cs`), and the class itself when it is concrete, in ordinal name order. The repository passes the `IDao<I<ConcreteClass>>` of each, in that order, to `TypeRepositoryBase`.
- **An abstract class with no concrete subclass fails generation**, naming the class, before any file of the batch is written. **So does a subtree class that is not among the generated classes** (`payload.Classes`), naming that class and the class of the repository, instead of surfacing after the copy as a compile error in Fabric.
- **Repositories are resolved through dependency injection.** Each implements `ITypeRepository<I<Class>>`. `RepositoryProvider` maps the name of each class that has subclasses to `GetRequiredService<ITypeRepository<I<Class>>>()`. It also holds, per such class, the class kinds of its concrete subtree as a static map read by `TryQueryConcreteClassKinds`, so that Fabric resolves nothing to learn them. A class kind without subclasses has no entry: `Resolve` throws and `TryResolve` returns `false`.
- **The `Type` suffix avoids a name clash** with Fabric's hand-written `ThingRepository` in the same namespace.
- **Fabric hand-writes the contracts** `IBaseRepository`, `ITypeRepository<TThing>`, which extends it and declares no member, and `IRepositoryProvider`, and the base class `TypeRepositoryBase`, which implements `IBaseRepository` over the DAOs it receives through `protected TypeRepositoryBase(params IBaseDao[] daos)` and raises `ArgumentNullException` for a null DAO, in namespace `Mycelium.Fabric.FunctionalDataServer.Persistence`. The generated code references them unqualified, so a missing contract is a compile error in Fabric.
- **Output**: staged only, into `bin/.../UML/_Mycelium.Fabric.AutoGenRepositories/`; goldens in `Expected/UML/AutoGenRepositories/` hold the repositories of the abstract classes in the representative class selection and the complete `RepositoryProvider.cs`. The committed destination is `Mycelium.Fabric.FunctionalDataServer/Persistence/AutoGenRepositories/` in `mycelium-fabric`, reached by the same reviewed manual copy.

### OpenAPI-driven generation (Carter route modules)

A second, independent pipeline generates the API routes that `mycelium-fabric` must expose. It serves two Fabric servers, selected by `CarterModuleTarget`:

| Target | Input (read-only) | Staged into `bin/.../OpenApi/` | Goldens | Committed destination in **`mycelium-fabric`** |
| --- | --- | --- | --- | --- |
| `ConcurrentServer` | `Resources/ptc-25-02-30.json` — the OMG **Systems Modeling API and Services** OpenAPI 3.1.0 document | `_Mycelium.Fabric.AutoGenModules/` | `Expected/OpenApi/AutoGenModules/` | `Mycelium.Fabric.ConcurrentServer/Modules/AutoGenModules/` |
| `FunctionalDataServer` | `mycelium-functional-data-service.openapi.json` — the **Functional Data Service** ICD (see the REST client pipeline below) | `_Mycelium.Fabric.FunctionalDataServer.AutoGenModules/` | `Expected/OpenApi/FunctionalDataServer/AutoGenModules/` | `Mycelium.Fabric.FunctionalDataServer/Modules/AutoGenModules/` |

- **Generator**: `Generators/OpenApiHandleBarsGenerators/OpenApiCarterModuleGenerator.cs` reads the document via `Microsoft.OpenApi`, groups operations by tag, and renders one `ICarterModule` per tag. The target picks the template — `Templates/OpenApi/carter-module-template.hbs` or `Templates/OpenApi/functional-data-carter-module-template.hbs` — and both render the route registration from `Templates/OpenApi/Partials/carter-module-routes-partial-template.hbs`. The `FunctionalDataServer` target also renders one `I<Tag>Operations` interface per tag that has an operation not marked `x-internal`, from `Templates/OpenApi/functional-data-operations-interface-template.hbs`. Every operation is generated, `x-internal` ones included: the server must serve them (`checkAccess` is the gateway's auth subrequest), unlike the REST client, which skips them.
- **Output**: staged only. The committed destination is reached by the same reviewed manual copy the `AutoGen*` folders use. Nothing is generated into `Mycelium.SDK/`.

Two rules specific to this pipeline:

- **What is generated depends on the target.** Each route is `app.MapX("<template>", <HandlerName>)` plus untyped metadata. For the `ConcurrentServer`, the generator emits `AddRoutes` and nothing else: handlers are hand-written **`static`** members of the companion partial, and the unqualified method-group reference is what makes a missing handler a compile error. For the `FunctionalDataServer`, it also emits the handler of every operation not marked `x-internal`: the handler binds the route identifiers, the request body (`ThingBody<T>`, `ThingsBody<T>`, or `ThingPatchBody<T>` for a `PATCH`) and the query parameters, declares the status codes of the ICD, and makes one call to `HandleAsync` or `HandleNoContentAsync` of Fabric's hand-written `ApiBase`, passing the call to the `I<Tag>Operations` member of the operation. Which service an operation calls is hand-written in Fabric. Generation fails, naming the operation, for a parameter or body name that clashes with a name the handler declares or with another parameter, for a `PATCH` whose body is a collection, and for a response declared under a key that is not one status code.
- **The algorithm lives in the `.hbs`.** Following the SysML2.NET idiom, the template owns the loops and the branching; the C# side is `Query*` predicates/collections and `Write*` identifier emitters in `Extensions/OpenApi{Document,Operation,Parameter,Tag}Extensions.cs`, registered through `HandleBarHelpers/OpenApi{Tag,Operation,Parameter}Helper.cs`. Do not pre-compose C# statements in C#.

Document loading is centralised in `Mycelium.SDK.CodeGenerator.Tests/OpenApi/OpenApiLoadingTestFixture.cs` (`ReadSystemsModelingApiAsync()`). It reads with `ValidationRuleSet.GetEmptyRuleSet()` — the default rule set throws `UriFormatException` because the OMG export gives every schema a `$id` the validator cannot resolve as a `Uri`. Reuse that helper rather than building a second reader.

### OpenAPI-driven generation (Functional Data REST client)

A further pipeline generates the client of Mycelium's own **Functional Data Service** from its interface control document (ICD), following the shape of SysML2.NET's `PsmApiClient` (STARIONGROUP/SysML2.NET#404). The OMG API is not covered here: its client is SysML2.NET's, reached through `SysML2.NET.REST` and wrapped by `SessionService`.

- **Input** (read-only): `mycelium-functional-data-service.openapi.json` from the `Mycelium.ICD.FunctionalDataService` package, which mycelium-model publishes. The generator project copies it unchanged into build/test output `Resources/` through the package-exported `$(MyceliumIcdFunctionalDataServiceOpenApiPath)`, as it does the model XMI. It is loaded by `OpenApiLoadingTestFixture.ReadFunctionalDataServiceApiAsync()`.
- **Generator**: `Generators/OpenApiHandleBarsGenerators/OpenApiRestClientGenerator.cs` renders `Templates/OpenApi/rest-client-template.hbs` once per tag into `<Tag>Api.cs`, a part of `public partial class FunctionalDataServiceClient`, and `Templates/OpenApi/rest-client-interface-template.hbs` once into `IFunctionalDataServiceClient.cs`; both share the signature partials under `Templates/OpenApi/Partials/`.
- **Output**: staged into the test project's `bin/.../OpenApi/_Mycelium.SDK.REST.AutoGenRestClient/`; goldens in `Expected/OpenApi/AutoGenRestClient/` hold the complete output. The committed destination is `Mycelium.SDK.REST/AutoGenRestClient/`, reached by the same reviewed manual copy the UML `AutoGen*` folders use, and gated by the committed-source parity test.

Rules specific to this pipeline:

- **The generator emits the operations and nothing else.** Sending a request, checking its status and reading its body are hand-written once in `Mycelium.SDK.REST/FunctionalDataServiceClient.cs` (`SendAsync`, `EnsureSuccessAsync`, `CreateContentAsync`, `ReadDataTransferObjectsAsync`, `Read<Schema>Async`); a member the generated code calls and that is missing is a compile error.
- **An operation marked `x-internal` is left out** (`QueryClientOperationGroups`): `checkAccess` serves nginx's `auth_request`, never a client, so the `Auth` tag yields no file.
- **The data transfer object is named by the `@type` constant of the schema, never by the schema** (`OpenApiSchemaExtensions.QueryClassName`). A union discriminated by `@type` becomes the interface of its root (`Thing` → `IThing`). A `…Patch` body carries the `@type` of its class, so PATCH sends the **complete** data transfer object; the server applies every member it carries.
- **A response is read in one of three ways**: no content → `Task`; an array of the union → `Task<IReadOnlyList<IThing>>`, because the include flags add the referenced and composed objects of other classes; a single referenced schema that is not a data transfer object → the C# type the reviewed table in `Partials/mapped-response-type-partial-template.hbs` maps it onto; the operations interfaces of the `FunctionalDataServer` use the same table (`Session` → the hand-written `Mycelium.SDK.DTO.Session` in `Mycelium.SDK/Dto/Session.cs`). Anything else, an unmapped schema, a parameter that is not a path UUID or a query boolean, a header parameter, or an optional request body fails generation.
- **A failed request throws; it does not return `ErrorOr`.** `FunctionalDataServiceException` carries the status code and the `description` of the `Error` body, or `null` when the body is not an `Error`. An `ErrorOr` service over the client, like `SessionService`, is a separate layer.
- **The client never handles a credential.** The gateway authenticates every request, so a host attaches the user's bearer token to the `HttpClient` it registers through a `DelegatingHandler`. Requests are relative to its `BaseAddress`, which ends with a slash so that a gateway prefix is kept.
- **The ICD and the data transfer objects come from different packages.** ICD 0.4.0 is aligned with `Mycelium.Model.Fabric` 0.5.0, whose properties differ from the 0.4.1 the DTOs are generated from (the `owning*` back-references); the class names are the same, so the client generates and compiles, but the payloads match only once the model package is bumped.

### PIM-driven generation (Fabric service and repository interfaces)

A third pipeline generates the service layer that the Carter modules delegate to, and the persistence layer that the services are written against, from the OMG **PIM** rather than from the REST binding. Both generators read the same model through the same loader and share the mapping helper; only their selection rule and their template differ.

- **Input** (read-only): `Resources/ptc-25-02-29.xmi` — "MOF XMI for Systems Modeling API PIM", fetched from <https://www.omg.org/spec/SystemsModelingAPI/20250201/Systems-Modeling-API.xmi>. It declares 6 service classes and **43** operations, and an `API_Model` package of **7** concrete record classes. (mycelium-fabric#10 says 88 operations; that figure is wrong.)
- **Generator**: `Generators/PimHandleBarsGenerators/PimServiceInterfaceGenerator.cs` reads the model via `uml4net.xmi` and renders `Templates/Pim/service-interface-template.hbs`. Output is one interface per service class, in namespace `Mycelium.Fabric.ConcurrentServer.Services.Pim`.
- **Output**: staged only, into the test project's `bin/.../Pim/_Mycelium.Fabric.AutoGenServices/`. The committed destination is `Mycelium.Fabric.ConcurrentServer/Services/Pim/AutoGenServices/` in the **`mycelium-fabric` repository**, reached by the same reviewed manual copy.
- **Generator**: `Generators/PimHandleBarsGenerators/PimRepositoryInterfaceGenerator.cs` renders `Templates/Pim/repository-interface-template.hbs`. Output is one interface per persisted record, in namespace `Mycelium.Fabric.ConcurrentServer.Persistence.Repositories`.
- **Output**: staged only, into the test project's `bin/.../Pim/_Mycelium.Fabric.AutoGenRepositories/`. The committed destination is `Mycelium.Fabric.ConcurrentServer/Persistence/Repositories/AutoGenRepositories/`, reached by the same reviewed manual copy.

Model loading is centralised in `Mycelium.SDK.CodeGenerator.Tests/Pim/PimXmiLoader.cs`, over the shared `Extensions/XmiReadingExtensions.cs`. It reads with `useStrictReading: false` — see the unresolvable reference below. Reuse that helper rather than building a second reader.

Rules specific to this pipeline:

- **A service is a class that owns operations**, not a class whose name ends in `Service`. Nothing is filtered: every operation is emitted, including the five with no REST endpoint.
- **Every generated interface extends `IBaseService`**, which Fabric **hand-writes** — it is a dependency-injection convenience, not a PIM element, so it is not generated here. The unqualified reference is what makes a missing base interface a compile error in Fabric, the same idiom the Carter modules use for their handlers.
- **The using block is a fixed literal; a foreign namespace that only a minority of the services need is written fully qualified instead of imported.** That is why the two KerML types and `SysML2.NET.Common.IData` appear qualified in the mapping tables — a fixed block stays correct without a predicate deciding which imports a given service requires. `System.Collections.Generic` is the deliberate exception: `IReadOnlyList` survives only on collection *inputs*, so four of the six files do not need it, but qualifying a BCL staple nine times reads far worse than an unused import.
- **Generated files open with `// <auto-generated />`**, before the copyright header. Roslyn only treats a file as generated when the marker is the file's *first* comment, so placing it inside the "THIS IS AN AUTOMATICALLY GENERATED FILE" banner lower down would be decorative and analyzers would still process the file. The other two pipelines do not carry the marker yet.
- **Signatures are `Task<ErrorOr<T>>`**; `[*]` becomes `IReadOnlyList<T>`, a void operation becomes `Task<ErrorOr<Success>>`, a collection-returning operation takes `SysML2.NET.PIM.QueryParameters`, and every operation ends in a `CancellationToken`. **Paging travels both ways.** The service takes `QueryParameters` so that persistence applies the page when it queries its store, and returns `SysML2.NET.PIM.PagedResult<T>` so the cursors come back with the rows. A plain `IReadOnlyList<T>` was tried and rejected: a `Page` is an epoch plus an identifier, and only 4 of the 15 collection-returning operations return a type carrying a timestamp (`Project`, `Commit`, `Branch`, `Tag`) — for the other 11 the module cannot derive the cursor from the rows, so it would need a second query. A collection *input* stays `IReadOnlyList<T>`; it is an argument, not a page. `[0..1]` becomes `T?` only when the mapped type is a value type — it is not turned into a C# optional parameter, because the PIM interleaves optional inputs with required ones and reordering them would change the declared signature.
- **The service layer is the DTO world, the PIM is the POCO world.** An input typed by a specialization of the abstract `Record` class names server-managed state the caller does not supply, so only its identifier travels: `Guid` / `Guid?` / `IReadOnlyList<Guid>`, with an `Id` / `Ids` suffix on the parameter name. An input typed by a `Data` realization or by a classifier with no identity at all (`Constraint`, `MergeResult`, `DataDifference`) carries content and keeps its `SysML2.NET.PIM.DTO.*` type. **Return types are never reduced.**
- **A record-creating or record-updating operation takes the record and drops every input its schema covers.** The rule is derived from the model in `Extensions/PimOperationExtensions.cs`, not from a table. It applies to an operation that returns a single concrete `Record` specialization and has at least one input naming a writable attribute of it that is navigable one way only. An input names an attribute directly, or once the record name is stripped from its front (`branchName` → `name`). A folded input typed differently from that attribute **fails loudly**. Every covered input is then dropped and the record parameter takes the place of the first one; inputs the schema does not cover keep their PIM position (`CreateCommitAsync(IReadOnlyList<DataVersion> change, Guid? branchId, Commit commit, …)`). An input is covered when it names an attribute, including the read-only `id` (which identifies the record an update changes, and so also tells an update from a creation) and a back-reference (`Query.project`). It is also covered when it is typed by the container that a back-reference of the record points to: `project` on `createBranch` ↔ `Branch.owningProject`, whose opposite `Project.branches` is a collection. The service resolves that target project from its scoped context. This applies to record-taking operations only: every other operation keeps its project identifier, because a read may target a project other than the one in scope. The exception is a composed part: a collection attribute whose opposite end is navigable, mandatory and single (`Commit.change` ↔ `DataVersion.commit`). `SysML2.NET.PIM.DTO.Commit.Change` is a `List<Guid>`, so the parts' content travels beside the record with its DTO type, as `CommitRequest.ToPimWithChange()` returns it. The generated `<param>` lists the writable members each operation reads, so `defaultBranch` appears on `updateProject` only, never on creation; everything else on the record is assigned by the service.
- **The decisions the PIM does not make live in the `.hbs`, as reviewed tables.** There are three, and all three are visible in the templates rather than compiled in: the §7.2 clause per service (editorial, not exported); the C# type behind the two unresolvable KerML `href`s; and the two inputs that are typed by a `Record` specialization yet carry content (`updateQuery.updateQuery`, `executeQuery.query`) — nothing in the model says that either is unsaved content rather than a reference. `setDefaultBranch.project` has the same shape as `updateQuery.updateQuery` (an input typed by the record the operation returns) yet is a reference, so no type-based rule replaces those two entries. `HandleBarHelpers/PimMappingHelper.cs` exists only to look a key up in such a table and to **fail loudly** on a key it has no mapping for.
- **Type names come from uml4net's own mapping.** `IType.QueryCSharpTypeName()` covers every type kind, and the three data types the PIM declares for itself (`UUID`→`Guid`, `ISO8601DateTime`→`DateTime`, `IRI`→`Uri`) are registered through `TypeExtensions.AddOrOverwriteCSharpTypeMappings` in `PimParameterExtensions.RegisterPimCSharpTypeMappings()`. Do not hand-roll a second type table. Two consequences: that mapping is **process-wide**, so only register names that occur in no other model generated here; and `ReservedCSharpNameMapper` must be applied only to a name that came through *unmapped*, because a mapped alias such as `string` is already a legal C# type and escaping it yields `@string`.
- **`HandlebarsHelpers.Register` is required.** Without it a dotted helper name is resolved as a path expression and a helper used as the argument of a block helper cannot be reduced, so every subexpression in these templates silently renders empty or fails to compile.

Rules specific to the repository half:

- **A persisted record is a concrete class that specializes the abstract `Record` class**, found by walking the nested packages of the model rather than by naming the `API_Model` package. That yields `Project`, `Branch`, `Tag`, `Commit`, `DataVersion`, `DataIdentity` and `Query`. `Record`, `CommitReference` and `Constraint` are abstract, `DataDifference` and `MergeResult` are operation results, and `ExternalData` / `ExternalRelationship` / `ProjectUsage` realize `Data` — versioned payload reached through the `DataVersion` that wraps it, not through a repository of its own.
- **The generated file is a marker; the contract itself is hand-written once.** Fabric declares `IRecordRepository<TRecord>` with the six members every record needs — `CreateAsync`, `ReadByIdAsync`, `ReadAsync`, `ReadByFilterAsync`, `UpdateAsync` and `DeleteAsync` — and this pipeline emits `public interface IBranchRepository : IRecordRepository<Branch> { }` and six more like it. Named contracts survive for dependency injection and for mocking, without the same six signatures and their XML docs being generated seven times over. The unqualified `IRecordRepository<>` reference is what makes a missing base contract a compile error in Fabric, the same idiom as `IBaseService`.
- **The CRUD surface is uniform, and is not narrowed to what the API exposes**, even though the PIM declares `update` for `Project` and `Query` only and declares no write at all for `DataVersion` or `DataIdentity` outside a commit. The store is a store; which of its operations the specification reaches is the service layer's concern.
- **Narrowing a read takes the specification's own filter object, so nothing per-record is generated for it.** `ReadByFilterAsync` takes a `SearchFilter` — Fabric's hand-written counterpart of the §7.1.4 `Constraint` tree, a property/operator/value leaf plus an AND/OR composite — and the property is a plain string. Earlier cuts of this pipeline generated one `ReadBy{Reference}Async` per single-valued reference, then a `{Record}Filter` class per record; both made every new query dimension a generated member. Fabric carries its own filter rather than the SDK's `Constraint` because `SysML2.NET.PIM.DTO.PrimitiveConstraint` does not specialize `Constraint`, which leaves that tree with no leaf.
- **The record classes carry no documentation in the export**, so the one-line summary of a repository interface is authored in the `.hbs` with the record name interpolated, rather than taken from `{{Documentation}}` as the service interfaces are. The §7.1 clause per record is the reviewed table this template carries.

Two known specification defects are handled deliberately rather than worked around in the resource:

- **`getQueryById` declares two return parameters** (`queryId` and `query`). C# has one result, so the **last** return parameter in document order is the result and every earlier one becomes an input — which yields the PSM-correct signature and drops nothing.
- **Four `ElementNavigationService` results are typed by `href` into `KerML Abstract Syntax.xml`**, a companion export OMG does not publish; the `KerML.xmi` it does publish uses different `xmi:id`s and cannot resolve them. `uml4net` therefore leaves `Parameter.Type` null and the raw `href` is the only key, which the template maps onto `SysML2.NET.Core.DTO.Root.Elements.IElement` / `IRelationship`. Any *other* unresolved reference fails loudly.

The PIM interface `Data` maps to **`SysML2.NET.Common.IData`**, whose own documentation records the same four realizations the XMI declares (`Element`, `ExternalData`, `ExternalRelationship`, `ProjectUsage`). It is not in `SysML2.NET.PIM.DTO`, so look in `SysML2.NET.Common` before concluding a PIM type has no counterpart. Substituting `IElement` would narrow the contract to one of the four and is wrong.

Two pipeline invariants that must be preserved:

- **Batch generation is all-or-nothing.** `UmlClassHandleBarsGenerator.GenerateAsync` renders and validates the *complete* batch — including the duplicate-filename check — **before** it creates the output directory, so a model that cannot be generated leaves no partial output behind. Keep that ordering; there is a test that proves it.
- **Output is byte-for-byte deterministic on a given platform.** `Generator.CodeCleanup` Roslyn-formats the source and normalises line endings to `Environment.NewLine`, and `Generator.WriteAsync` writes UTF-8 **without** BOM. The line ending deliberately follows the platform rather than being pinned: a golden file is compared against output generated beside it, so both sides move together and the comparison holds on Windows and on `ubuntu-latest` with no `.gitattributes` entry to add for each new `AutoGen*` folder. Pinning CRLF leaves the generated side anchored while the checked-out golden follows the platform, which fails on Linux only. Deterministic ordering of properties and generalizations lives in `Mycelium.SDK.CodeGenerator/Extensions/ClassExtensions.cs` (`OrderProperties` puts `id` first, then orders case-insensitively, then ordinally, then by `XmiId`). Never introduce anything non-deterministic (timestamps, hash-ordered collections) into generated output — the whole verification model rests on exact comparison.

### Core-driven generation (Fabric core-data service provider and element DAOs)

A fourth pipeline generates, for Fabric, the provider that maps the data transfer object type of every concrete SysML v2 / KerML metaclass onto its core-data service, and one data access object per concrete metaclass.

- **Input** (read-only): `Resources/SysML_only_xmi.uml`, which imports `Resources/KerML_only_xmi.uml` — the abstract-syntax exports SysML2.NET generates its `SysML2.NET.Core` types from, taken unchanged from the SysML2.NET release Fabric consumes. Both reference the UML primitives through `pathmap://UML_LIBRARIES/UMLPrimitiveTypes.library.uml`, which the shared loader maps onto uml4net's own embedded `PrimitiveTypes.xmi`, written once per process to a temporary file because uml4net resolves a path map only to a file; without it every `String` or `Boolean` property has a null type, and is then taken for a reference. No local copy is kept in `Resources/` (#69). Loading is centralised in `Mycelium.SDK.CodeGenerator.Tests/Core/CoreXmiLoader.cs`.
- **Generator**: `Generators/CoreHandleBarsGenerators/CoreServiceProviderGenerator.cs` renders `Templates/Core/service-provider-template.hbs` once, over every metaclass.
- **Output**: staged only, into the test project's `bin/.../Core/_Mycelium.Fabric.AutoGenCoreServices/`. The committed destination is `Mycelium.Fabric.ConcurrentServer/Services/AutoGenCoreServices/` in `mycelium-fabric`, reached by the same reviewed manual copy.
- **Generator**: `Generators/CoreHandleBarsGenerators/CoreElementDaoGenerator.cs` renders `Templates/Core/element-dao-template.hbs` once per concrete metaclass into `<Metaclass>Dao.cs`.
- **Output**: staged only, into `bin/.../Core/_Mycelium.Fabric.AutoGenElementDao/`; goldens in `Expected/Core/AutoGenElementDao/` hold `ElementDaoProvider.cs` and the DAOs of the concrete metaclasses listed in `Expected/RepresentativeElementClasses.cs`, which mirrors the INTERESTING CLASSES of the uml4net model inspector report of `SysML_only_xmi.uml`. The committed destination is `Mycelium.Fabric.ConcurrentServer/Persistence/Dao/AutoGenElementDao/`, in namespace `Mycelium.Fabric.ConcurrentServer.Persistence.Dao`.

Rules specific to the element DAOs:

- **The storage census is the one the SysML2.NET schema (`SysML2.NET.Dal`, `0001_initial.sql`) is generated from**, re-expressed on the uml4net types (`QueryStoredOwnProperties`, `QueryStorageClasses`, `QueryJsonExcludedProperties` in `Extensions/ClassExtensions.cs`; `QuerySnakeCaseName`, `QueryPostgreSqlTypeName`). A class's stored properties are uml4net's `QueryIntroducedNonDerivedProperties` — the non-derived properties none of its direct generalizations carries, minus same-name redefinitions; single-valued ones are columns of `<class>_version` (`element_version` for `Element`), multi-valued ones the ordered link table `<class>_<property>`. A mismatch with the schema surfaces only at runtime, in Fabric's PostgreSQL integration fixture.
- **What a metaclass writes is decided per concrete metaclass** (`QueryWrittenScalarProperties`, `QueryWrittenMultiProperties`, over uml4net's `QueryIsDerivedByRedefinition`): a stored property whose chain of redefinitions in the metaclass ends on a derived property gets no column value, no link rows and no `stored_json` key for it — the rule of SysML2.NET#453, whose `CHECK` constraints reject such a value. Every `<class>_version` row also carries the metaclass's `class_kind`.
- **A generated DAO is SQL only**: its `ClassKind` and two constant statements. Fabric's hand-written `ElementDaoBase<TElement>` serializes the payloads, binds `project_id`, `class_kind`, `version_ids`, `identity_ids`, `commit_ids` and `payloads`, writes deletions and deserializes reads.
- **The generator also emits `ElementDaoProvider.cs`**: two static maps (exact DTO type → `GetRequiredService<IElementDao<TDto>>()`, class kind → DTO type) handed to Fabric's hand-written `ElementDaoProviderBase`. Fabric registers every DAO under its `IElementDao<TDto>` with a **scoped** lifetime, never singleton, and the provider is scoped too, so it resolves the DAOs of its own scope.
- **`stored_json` never holds a reference nor a derived value**: the write statement removes those keys from the payload before storing it (`QueryJsonExcludedProperties`), and the read statement merges the references back from their columns and link tables.

Rules specific to this pipeline:

- **A generated metaclass is a concrete class that specializes `Element`**, in the SysML model or in a model it imports (`QueryConcreteElementClasses` in `Extensions/PackageExtensions.cs`). The set must equal the concrete DTO classes of SysML2.NET; a metaclass that has no DTO there would not compile in Fabric.
- **No per-metaclass service is generated.** Every change goes through the commit pipeline and every read is by commit, so Fabric needs no per-metaclass object: its hand-written open generic `CoreDataService<TElement>` serves every metaclass, registered once as `ICoreDataService<>`, and metaclass-specific behaviour is written as rules and effects.
- **The data type → service mapping is what is generated.** `CoreDataServiceProvider` (implementing Fabric's hand-written `ICoreDataServiceProvider`) holds a static map from each exact DTO class to the resolution of `ICoreDataService<I{Metaclass}>`, returned as Fabric's untyped `ICoreDataService` that the generic interface specializes — the shape of the JSON `SerializationProvider`. Every DTO type is written fully qualified, because KerML has a metaclass named `Type`.

### The UML model is READ-ONLY

**Every file under `Resources/*.xmi` is produced by an external modelling tool (Enterprise Architect) and is consumed here read-only.** This covers `FunctionalData.xmi`, `CSharp_Primitives.xmi` and `PrimitiveTypes.xmi` alike. **Never edit one** — not a one-character change, and not temporarily to test a hypothesis.

Reason: this repository holds an *export*, not the master model. A local edit is silently destroyed by the next export, is invisible to the architect who owns the model, and desynchronises the SDK from the authoritative source. It also cannot be reviewed — nobody diffs a 217 KB XMI in a PR.

**When work genuinely requires a model change** — a new class, property, association, multiplicity or enumeration literal — stop and **write up the proposed UML improvement**: which element, what type and multiplicity, and why the generated code needs it. That proposal is shared with the **architect**, who owns the model. A developer does not update the model directly, and neither does the agent. Work resumes once a new export has been dropped into `Resources/`.

Corollaries:

- A generator that cannot handle the model must **fail loudly** (it already does). Never "work around" a modelling problem by touching the XMI — the fix is either a template/helper change or a model proposal.
- The one place a model is legitimately mutated is **in memory, inside a negative test**: `UmlDtoGeneratorTestFixture` and `UmlPocoGeneratorTestFixture` set `idProperty.Type = null!` on the object graph returned by the reader to exercise the all-or-nothing preflight. That mutates a freshly-read in-memory object, never the file on disk. It is correct as written — do not "fix" it, and do not cite it as precedent for editing `Resources/`.

### Regenerating the committed AutoGen files

**The CodeGenerator has no console entry point.** It is a library (`IsPackable=false`, no `OutputType`); there is no `dotnet run` for it. Generation happens only through the test fixtures. Do not invent a CLI command.

The loop runs when either of two things happens: **a new XMI export has been dropped into `Resources/`** by the architect, or **a `.hbs` template, Handlebars helper or generator has changed**. There is no step in which anyone edits an XMI.

1. Apply the template / helper / generator change — or, for a new export, start straight at step 2.
2. Run the code-generator tests:
   `dotnet test Mycelium.SDK.CodeGenerator.Tests/Mycelium.SDK.CodeGenerator.Tests.csproj`
3. **Look at the `Expected` golden-file comparisons first.** These are the human-reviewed representative files under `Mycelium.SDK.CodeGenerator.Tests/Expected/UML/AutoGen{DTO,POCO,Enum}/`, compared by the `[Category("Expected")]` tests. A failure there means the *reviewed contract* changed and needs a deliberate human decision — update the golden files only once the new output has been judged correct.
4. Once the `Expected` comparisons are green, **manually diff** the staged output against the committed SDK sources (WinMerge or an equivalent diff tool) to track exactly what changed. **This human review step is required and must not be skipped or simulated by the agent.**
   - staged output: `Mycelium.SDK.CodeGenerator.Tests/bin/<Configuration>/net10.0/UML/_Mycelium.SDK.AutoGen{DTO,POCO,Enum}/`
   - committed source: `Mycelium.SDK/AutoGen{DTO,POCO,Enum}/`
5. If the changes are accepted, copy the staged files from `bin` into the matching `Mycelium.SDK/AutoGen*` folder and re-run the tests. The `Verify_that_complete_batch_matches_committed_*` / `VerifyThatCompleteStagedOutputMatchesCommittedAutoGenEnum` fixtures are the gate and must be green.

The agent's role stops at step 3: it can change the template, helper or generator and run the tests, but the diff review and the copy into `Mycelium.SDK/AutoGen*` are the user's calls — and the model itself is never the agent's to change.

### DTO vs POCO Pattern

Every FunctionalData class is generated twice from the same UML class:

- **DTO** (Data Transfer Object) — namespace `Mycelium.SDK.DTO`, folder `Mycelium.SDK/AutoGenDTO/`. References to other elements become `Guid` / `Guid?` / `List<Guid>`. Derived and derived-union properties are **excluded** (`ClassExtensions.IsDtoProperty`). This is the transport/serialization shape.
- **POCO** (Plain Old CLR Object) — namespace `Mycelium.SDK.POCO`, folder `Mycelium.SDK/AutoGenPOCO/`. References become resolved interface references (`IOwnership`, `List<IOwnership>`). Derived properties **are** included, emitted as `public bool Foo => this.ComputeFoo();` (see `HandleBarHelpers/PropertyHelper.cs` → `QueryPocoImplementationSuffix`). This is the in-memory object graph.
- **Enumerations** are shared by both and generated once, into the root `Mycelium.SDK` namespace, under `Mycelium.SDK/AutoGenEnum/`.

Each form gets its own interface (`I{ClassName}`) in its own namespace; abstract UML classes produce an interface only, no concrete class. Collection properties on concrete POCOs are initialised to `[]`; optional scalars become `T?` only when the mapped type is a value type (`Extensions/PropertyExtension.cs` → `QueryPocoElementIsValueType`).

**Hand-coded POCO behaviour lives in `Mycelium.SDK/Poco/`**, never in `AutoGenPOCO/`. A derived property generated as `=> this.Compute{PropertyName}()` is satisfied by a `partial class` in `Mycelium.SDK/Poco/` supplying `private {Type} Compute{PropertyName}()`. The reference implementation is `Mycelium.SDK/Poco/ProjectMember.cs` (`ComputeIsOutsideCollaborator`) — it throws `InvalidOperationException` with a descriptive message for each missing link in the object graph rather than returning a silently wrong answer.

### Namespace Convention

- `Mycelium.SDK.DTO` — generated DTO interfaces and classes
- `Mycelium.SDK.POCO` — generated POCO interfaces and classes, plus their hand-coded partials
- `Mycelium.SDK` — generated enumerations

### Naming and identifier rules

`ReservedCSharpNameMapper.Map` (`Mycelium.SDK.CodeGenerator/Extensions/ReservedCSharpNameMapper.cs`) is the single gate for turning a modelled name into a C# identifier: it `@`-escapes reserved keywords, passes a valid identifier through unchanged, and throws `ArgumentException` when the name cannot be represented without changing the modelled value. Never hand-roll an escape or a sanitiser elsewhere.

UML class `Foo` → interface `IFoo` in both DTO and POCO namespaces. Property names are `CapitalizeFirstLetter()`-ed and then mapped.

### Project Dependency Graph

```
Mycelium.SDK (netstandard2.1; net10.0)
  ├── AutoGenDTO/   - generated DTO interfaces + classes (Mycelium.SDK.DTO)
  ├── AutoGenPOCO/  - generated POCO interfaces + classes (Mycelium.SDK.POCO)
  ├── AutoGenEnum/  - generated enumerations (Mycelium.SDK)
  └── Poco/         - hand-coded POCO partials (Compute* companions)

Mycelium.SDK.CodeGenerator (net10.0, not packaged)
  ├── Generators/UmlHandleBarsGenerators/ - DTO / POCO / Enum generators
  ├── HandleBarHelpers/                   - Handlebars helper registrations
  ├── Extensions/                         - UML class / property / name queries
  └── Templates/Uml/                      - *.hbs templates (copied to output)

Mycelium.SDK.REST (netstandard2.1; net10.0)
  ├── AutoGenRestClient/             - generated Functional Data Service client (Mycelium.SDK.REST)
  ├── FunctionalDataServiceClient.cs - hand-coded request plumbing of the client
  ├── SessionService.cs              - ErrorOr session over the SysML2.NET REST client
  ├── SessionState.cs               - immutable connection and native revision snapshot
  ├── OperationQueue.cs             - single-reader operation ordering and lifetime
  ├── ConnectionContext.cs          - pinned reads and reader-scoped native mutations
  ├── ModelChangeNotifierService.cs  - branch-scoped notification application and ordered delivery
  ├── CommitService.cs               - ErrorOr submission of one change set as a commit
  └── ChangeSet.cs                   - identity-keyed pending puts and deletions

Mycelium.SDK.Tests (net10.0)                - runtime contract of the generated SDK
Mycelium.SDK.REST.Tests (net10.0)           - REST client and session behaviour, over RichardSzalay.MockHttp
Mycelium.SDK.CodeGenerator.Tests (net10.0)  - model validation, generation, golden files
```

Further `*.Tests` projects are expected; this list is not exhaustive. A new one follows the baseline in `TESTING.md` § "Adding a new test project".

### Target Frameworks

- Core library (`Mycelium.SDK`): `netstandard2.1;net10.0`, `LangVersion 14.0`
- `Mycelium.SDK.CodeGenerator` and **every** `*.Tests` project: `net10.0`

## Key Conventions

- **Paths are ALWAYS repo-relative — NEVER absolute.** This applies to every path the agent writes anywhere: code comments, XML doc `<see cref="…"/>` and prose, error and log messages, commit messages, PR bodies, GitHub issue bodies and plan files (e.g. say `Mycelium.SDK/Poco/ProjectMember.cs`, NOT `C:\CODE\Mycelium\mycelium-sdk\Mycelium.SDK\Poco\ProjectMember.cs` and NOT `/c/CODE/Mycelium/...`). Use forward slashes. Reason: absolute paths are user- and machine-specific — they leak the local filesystem into the repo and into communication with other contributors, break for everyone else, and go stale on rename or move. The ONLY exception is the `Read` / `Edit` / `Write` tool `file_path` parameter, which the tool implementation requires to be absolute; those tool arguments are not user-visible artifacts. Everything you author as content must be repo-relative.
- **Code style is defined in `.github/CONTRIBUTING.md`** — read it before writing C#. In short: 4 spaces (no tabs), no `_` prefix on members, explicit `this.` for instance members, `var` unless the inferred type is not obvious, C# type aliases (`int`, `string`), long descriptive names, braces on every block even single-line, `using` statements **inside** the namespace, no regions.
- Every source file carries the Starion Apache-2.0 file header exactly as `Mycelium.SDK.sln.DotSettings` defines it (`FileHeaderText`); ReSharper users get it automatically from that file.
- Commit messages use prefix tags: `[Add]`, `[Update]`, `[Remove]`, `[Fix]`.
- **`PackageReleaseNotes` format.** Each release replaces the previous notes. The element spans several lines, with one change per line, indented one level deeper than the element. Each line starts with `[Add]`, `[Update]`, `[Remove]` or `[Fix]`, in that order, states the effect a consumer sees, ends with the issue number as `(#123)` and has no trailing period. A package with no change of its own carries the single line `[Update] Aligned with Mycelium.SDK <version> - no functional change`.
- Branches: `main` is the release branch, `development` is the integration branch. **All feature work branches from and targets `development`**; `main` is downstream only.
- CI: GitHub Actions — `.github/workflows/CodeQuality.yml` (build, test, SonarCloud coverage), `codeql-analysis.yml`, `nuget-reference-check.yml`, plus Dependabot.
- License: Apache-2.0. An SBOM is generated during pack (`GenerateSBOM`).
- **`Resources/*.xmi` is read-only** — an external Enterprise Architect export, never edited in this repository. A needed model element is raised as a UML proposal to the architect, not applied locally; see "The UML model is READ-ONLY" above. Files under `AutoGen*` are likewise never hand-written.
- **Generated code destined for another solution is never this agent's to compile.** When a generator here emits source for a different solution — the Carter modules for `mycelium-fabric`, for example — verifying that the emitted C# compiles is the consuming solution's responsibility. Do not create scratch projects, probe builds or compile harnesses to type-check generated output. What this repository guarantees is that generation is deterministic and matches its reviewed goldens; compilation is proven downstream.
- **`Resources/ptc-25-02-29.xmi` is read-only** — the OMG Systems Modeling API and Services PIM export, on exactly the same footing as the other resources. Never edit it, not even to correct the `getQueryById` double return or to supply the missing `KerML Abstract Syntax.xml` references; both are handled in the template and documented above. A genuine defect is raised with OMG.
- **The Functional Data Service ICD is read-only** — `mycelium-functional-data-service.openapi.json` arrives in the `Mycelium.ICD.FunctionalDataService` package and is copied unchanged into `Resources/` at build time. Never patch it; a defect is raised in `mycelium-model`, and a new version arrives as a package bump.
- **`Resources/ptc-25-02-30.json` is read-only** — the OMG Systems Modeling API and Services OpenAPI document, on exactly the same footing as the XMI exports. Never edit it, not even to work around a specification quirk. A generator that cannot handle the document must fail loudly; a genuine defect in the specification is raised with OMG, not patched locally. (One such quirk is live today: `datatypeId` is typed `format: uri` yet sits in a single path segment, which cannot match a URI containing a slash. The route is generated unconstrained and the question left open deliberately.)
- **`Resources/SysML_only_xmi.uml` and `Resources/KerML_only_xmi.uml` are read-only** — the SysML v2 / KerML abstract-syntax exports, on the same footing as the other resources. They are replaced only together with the SysML2.NET version Fabric consumes, never edited.

## Quality rules

- Guard every public generator entry point with `ArgumentNullException.ThrowIfNull` / `ArgumentException.ThrowIfNullOrEmpty` and document the result with an `<exception>` XML doc tag — the pattern used throughout `Mycelium.SDK.CodeGenerator`.
- **Never use `<inheritdoc />`.** Write the full XML documentation on every member, an interface implementation or an override included, so that it reads where the member is declared.
- Throw `InvalidOperationException` with a message that names the offending element (`property.Describe()`, `umlClass.XmiId`) when the model is unusable. A generator must fail loudly on a bad model, never emit a plausible-but-wrong file.
- Prefer LINQ for projection, filtering and aggregation (`items.Where(...).Select(...).ToArray()`) over hand-rolled `foreach` + `if` + `.Add()` loops. The one exception is straightforward positional or range access on a concrete `List`/array, where the indexer/range syntax is both clearer and faster (`list[^1]` beats `list.Last()`).
- **Flatten a `foreach` with a leading-`if` filter by pushing the predicate into `.Where(...)`** on the iterated source, so the loop body is the unguarded action: `foreach (var end in association.MemberEnd.Where(end => !string.IsNullOrWhiteSpace(end.Name)))` rather than a `continue` guard inside the body. Same for `.OfType<T>()` instead of a runtime `is`-check plus cast. Exceptions: the predicate has observable side effects, or it is too long to read inline (extract it to a named local function and still call it from the `.Where(...)`).
- Prefer C# collection expressions (`[a, b, c]`, `[..xs]`, `[]`) over `new[] { … }`, `new List<T> { … }`, `new T[] { … }` — in production code *and* in tests. Fall back to explicit construction only when type inference cannot pick the right collection type.
- **Always use C# auto-properties** (`public T Foo { get; set; }`, `{ get; init; }`, `{ get; }`) — never pair a private backing field with a full-getter property when there is no non-trivial logic. Mere storage is not a justification for a backing field.
- Prefer switch expressions over if-else chains when mapping one value to another (the `property.Type switch { IClass => …, IEnumeration => …, … }` shape used across `Extensions/PropertyExtension.cs`).
- Prefer comparing `Count` to 0 rather than using `Any()`, both for clarity and for performance.
- Prefer `string.IsNullOrWhiteSpace` over `string.IsNullOrEmpty` when checking a non-nullable string.
- Prefer C# property patterns (`x is IType { Prop: value }`) over the declared-variable-plus-predicate form when the narrowed variable is consulted only once.
- Prefer method-group syntax over a lambda that merely forwards the call: `.Select(DescribeAssociationEnd)` rather than `.Select(end => DescribeAssociationEnd(end))`. Fall back to a lambda when the body does more than the bare call, when overload resolution is ambiguous, or when explicit type arguments are needed.
- Use meaningful variable names in every context — `umlClass`, `generatedFile`, `associationEnd`, never `c`, `f`, `e`.
- Use `NotSupportedException` (not `NotImplementedException`) for placeholder or stub members that require a manual implementation.
- Surround every braced block (`if`, `else if`, `while`, `for`, `foreach`, `switch`, `using`, `try`/`catch`/`finally`, `lock`, `do…while`) with a blank line on both sides. The rule does not apply at the very start or end of a method body, nor between a `}` and a continuation keyword (`else`, `catch`, `finally`) belonging to the same control flow.
- Use ordinal string comparison (`StringComparer.Ordinal`, `StringComparison.Ordinal`) for anything that feeds generated output or a file-name comparison. Culture-sensitive comparison would make generation machine-dependent.

## Branch & PR workflow (MANDATORY)

Direct pushes to `development` or `main` are forbidden. All work lives on a feature branch.

**Agent boundaries are strict and minimal**:

1. The agent **must NOT auto-commit, EVER.** `git commit` is the user's responsibility — no exceptions, no asking, no "for convenience". The user reviews `git diff` and commits manually.
2. The agent **must NOT push commits, open PRs, or merge by default.** Push, PR and merge are the user's job too. The agent performs push/PR only if the user explicitly asks for it in-conversation; otherwise it stays out of git remote operations entirely.
3. **When the agent creates a branch**, it must:
   - create it locally with `git switch -c <branch> origin/development`, AND
   - **immediately push the empty branch to `origin`** with `git push -u origin <branch>`, so the remote ref exists at the same commit as `origin/development` and the user's later push of the actual commit becomes a trivial fast-forward.

   This is the only push the agent performs by default. It is safe because the branch tip equals `origin/development`'s tip — no new commits, no force flags, no risk of overwriting.
4. **At the end of any task that creates a branch**, the agent stops with a final summary that includes:
   - the in-scope files modified, the test counts, and any verdicts,
   - a **pre-filled commit message** using the `[Add]` / `[Update]` / `[Remove]` / `[Fix]` prefix tag — single line, no body, no `Co-Authored-By` trailer, no "🤖 Generated with …" footer,
   - a handoff line telling the user how to stage, commit and push themselves. Example:
     > Review `git diff`, stage the in-scope files (`git add <path> …` — NEVER `-A` / `.`), commit with the message above, then `git push` (the remote branch already exists, so this is a fast-forward — no `-u` needed). Open the PR yourself via the GitHub UI or `gh pr create --base development`.
   - This is the end of the agent's involvement. **The agent does NOT proceed to push the commit, does NOT open the PR**, unless the user explicitly asks. Typical case: the user handles both.

**If the user does explicitly ask the agent to push or open the PR** (rare; user-initiated only):

- The agent verifies: the current branch is not `development`/`main`, and `git status --porcelain` is empty.
- Then `git push origin <branch>` — NEVER `--force`, NEVER `--force-with-lease`, NEVER `--no-verify`.
- Then `gh pr create --base development --head <branch> --title "…" --body-file <pr-body-tmp>` — NEVER `--base main`, NEVER `--draft` unless the user asked.

**Failure modes**:

- `git push -u origin <branch>` (step 3) fails because the branch already exists on origin → abort, surface to the user, do not force.
- Branch creation requested but the current branch is `development` or `main` AND the user asked for in-place work → REFUSE. Feature work must live on a feature branch first.
- If the user asks the agent to push a commit that the agent itself made (somehow), refuse and surface the policy violation. The agent's commits are forbidden by construction; if one exists, it is a bug that needs human review.

**Why this split**: the user is the reviewer of record. The commit is the review and the push is the delivery — both are the user's calls. The agent's git involvement is bounded to (a) creating the branch locally and pushing the empty ref, so the user's later push is frictionless, and (b) leaving the rest alone.
