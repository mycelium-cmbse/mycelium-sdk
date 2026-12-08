// ------------------------------------------------------------------------------------------------
//  <copyright file="ClassHelper.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.CodeGenerator.HandleBarHelpers
{
    using HandlebarsDotNet;

    using Mycelium.SDK.CodeGenerator.Extensions;

    using uml4net.StructuredClassifiers;

    /// <summary>
    /// Provides Handlebars support for UML classes used to generate DTOs, DTO validators, POCOs and DAOs.
    /// </summary>
    public static class ClassHelper
    {
        /// <summary>
        /// Registers the DTO class helpers.
        /// </summary>
        /// <param name="handlebars">
        /// The Handlebars environment in which the DTO class helpers are registered.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="handlebars" /> is <see langword="null" />.
        /// </exception>
        public static void RegisterDtoClassHelper(this IHandlebars handlebars)
        {
            ArgumentNullException.ThrowIfNull(handlebars);

            handlebars.RegisterHelper("Class.QueryDtoInterfaceProperties",
                (_, arguments) => arguments.QuerySingle<IClass>("{{Class.QueryDtoInterfaceProperties}}").QueryDtoInterfaceProperties());

            handlebars.RegisterHelper("Class.QueryDtoImplementationProperties",
                (_, arguments) => arguments.QuerySingle<IClass>("{{Class.QueryDtoImplementationProperties}}").QueryDtoImplementationProperties());

            handlebars.RegisterHelper("Class.WriteDtoInterfaceIdentifier", (writer, _, arguments) =>
            {
                var umlClass = arguments.QuerySingle<IClass>("{{Class.WriteDtoInterfaceIdentifier}}");

                writer.WriteSafeString(QueryGeneratedInterfaceIdentifier(umlClass));
            });

            handlebars.RegisterHelper("Class.WriteDtoInterfaceGeneralizations", (writer, _, arguments) =>
            {
                var umlClass = arguments.QuerySingle<IClass>("{{Class.WriteDtoInterfaceGeneralizations}}");
                var inheritance = string.Join(", ", umlClass.QueryGeneralizations().Select(QueryGeneratedInterfaceIdentifier));

                if (inheritance.Length > 0)
                {
                    writer.WriteSafeString($" : {inheritance}");
                }
            });
        }

        /// <summary>
        /// Registers the DTO validator shape and inheritance helpers for the complete loaded class set.
        /// </summary>
        /// <param name="handlebars">
        /// The Handlebars environment in which the DTO validator inheritance helpers are registered.
        /// </param>
        /// <param name="classes">
        /// The complete loaded Fabric class set used to identify abstract classes and concrete parents requiring generic validators.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="handlebars" /> or <paramref name="classes" /> is <see langword="null" />.
        /// </exception>
        public static void RegisterDtoValidatorClassHelper(this IHandlebars handlebars, IEnumerable<IClass> classes)
        {
            ArgumentNullException.ThrowIfNull(handlebars);
            ArgumentNullException.ThrowIfNull(classes);

            var genericClasses = classes.Where(umlClass => umlClass.IsAbstract)
                .Concat(classes.SelectMany(umlClass => umlClass.QueryGeneralizations()))
                .ToHashSet<IClass>(ReferenceEqualityComparer.Instance);

            handlebars.RegisterHelper("Class.QueryIsGenericDtoValidator",
                (_, arguments) => genericClasses.Contains(arguments.QuerySingle<IClass>("{{Class.QueryIsGenericDtoValidator}}")));

            handlebars.RegisterHelper("Class.QueryDtoValidatorParent",
                (_, arguments) => arguments.QuerySingle<IClass>("{{Class.QueryDtoValidatorParent}}").QueryGeneralizations().SingleOrDefault());

            handlebars.RegisterHelper("Class.WriteDtoValidatorBaseClass", (writer, _, arguments) =>
            {
                var umlClass = arguments.QuerySingle<IClass>("{{Class.WriteDtoValidatorBaseClass}}");
                var parent = umlClass.QueryGeneralizations().SingleOrDefault();
                var typeArgument = genericClasses.Contains(umlClass) ? "T" : $"Mycelium.SDK.DTO.{QueryGeneratedInterfaceIdentifier(umlClass)}";
                var baseIdentifier = parent == null ? "AbstractValidator" : ReservedCSharpNameMapper.Map($"{parent.Name}Validator");

                writer.WriteSafeString($"{baseIdentifier}<{typeArgument}>");
            });
        }

        /// <summary>
        /// Registers the class helpers that place a generated service in the generalization hierarchy of the classes being generated: whether its
        /// service is generic and the base class it derives from. A class's service is generic when the class is abstract or has subclasses.
        /// </summary>
        /// <param name="handlebars">
        /// The Handlebars environment in which the service hierarchy helpers are registered.
        /// </param>
        /// <param name="classes">
        /// The classes being generated, whose generalizations decide which classes have subclasses.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="handlebars" /> or <paramref name="classes" /> is <see langword="null" />.
        /// </exception>
        public static void RegisterServiceHierarchyClassHelper(this IHandlebars handlebars, IEnumerable<IClass> classes)
        {
            ArgumentNullException.ThrowIfNull(handlebars);
            ArgumentNullException.ThrowIfNull(classes);

            var genericClasses = classes.Where(umlClass => umlClass.IsAbstract)
                .Concat(classes.SelectMany(umlClass => umlClass.QueryGeneralizations()))
                .ToHashSet<IClass>(ReferenceEqualityComparer.Instance);

            handlebars.RegisterHelper("Class.QueryIsGenericService",
                (_, arguments) => genericClasses.Contains(arguments.QuerySingle<IClass>("{{Class.QueryIsGenericService}}")));

            handlebars.RegisterHelper("Class.WriteServiceBaseClass", (writer, _, arguments) =>
            {
                var umlClass = arguments.QuerySingle<IClass>("{{Class.WriteServiceBaseClass}}");
                var parent = umlClass.QueryGeneralizations().SingleOrDefault();
                var typeArgument = genericClasses.Contains(umlClass) ? "TThing" : QueryGeneratedInterfaceIdentifier(umlClass);
                var baseIdentifier = parent == null ? "ServiceBase" : ReservedCSharpNameMapper.Map($"{parent.Name}Service");

                writer.WriteSafeString($"{baseIdentifier}<{typeArgument}>");
            });
        }

        /// <summary>
        /// Registers the class helper that lists, for a generated repository, the concrete classes of the subtree of a class among the classes
        /// being generated.
        /// </summary>
        /// <param name="handlebars">
        /// The Handlebars environment in which the repository class helper is registered.
        /// </param>
        /// <param name="classes">
        /// The classes being generated, whose generalizations decide the subtree of each class.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="handlebars" /> or <paramref name="classes" /> is <see langword="null" />.
        /// </exception>
        public static void RegisterRepositoryClassHelper(this IHandlebars handlebars, IEnumerable<IClass> classes)
        {
            ArgumentNullException.ThrowIfNull(handlebars);
            ArgumentNullException.ThrowIfNull(classes);

            var generatedClasses = classes.ToArray();

            handlebars.RegisterHelper("Class.QueryConcreteSubtreeClasses",
                (_, arguments) => arguments.QuerySingle<IClass>("{{Class.QueryConcreteSubtreeClasses}}").QueryConcreteSubtreeClasses(generatedClasses));
        }

        /// <summary>
        /// Registers the POCO class helpers independently of the DTO class helpers.
        /// </summary>
        /// <param name="handlebars">
        /// The Handlebars environment in which the POCO class helpers are registered.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="handlebars" /> is <see langword="null" />.
        /// </exception>
        public static void RegisterPocoClassHelper(this IHandlebars handlebars)
        {
            ArgumentNullException.ThrowIfNull(handlebars);

            handlebars.RegisterHelper("Class.QueryPocoInterfaceProperties",
                (_, arguments) => arguments.QuerySingle<IClass>("{{Class.QueryPocoInterfaceProperties}}").QueryPocoInterfaceProperties());

            handlebars.RegisterHelper("Class.QueryPocoImplementationProperties",
                (_, arguments) => arguments.QuerySingle<IClass>("{{Class.QueryPocoImplementationProperties}}").QueryPocoImplementationProperties());

            handlebars.RegisterHelper("Class.WritePocoInterfaceIdentifier", (writer, _, arguments) =>
            {
                var umlClass = arguments.QuerySingle<IClass>("{{Class.WritePocoInterfaceIdentifier}}");
                writer.WriteSafeString(QueryGeneratedInterfaceIdentifier(umlClass));
            });

            handlebars.RegisterHelper("Class.WritePocoInterfaceGeneralizations", (writer, _, arguments) =>
            {
                var umlClass = arguments.QuerySingle<IClass>("{{Class.WritePocoInterfaceGeneralizations}}");

                var inheritance = string.Join(", ", umlClass.QueryGeneralizations().Select(QueryGeneratedInterfaceIdentifier));

                if (inheritance.Length > 0)
                {
                    writer.WriteSafeString($" : {inheritance}");
                }
            });
        }

        /// <summary>
        /// Registers the class helpers that describe how a class is stored in the PostgreSQL schema, for DAO generation.
        /// </summary>
        /// <param name="handlebars">
        /// The Handlebars environment in which the DAO class helpers are registered.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="handlebars" /> is <see langword="null" />.
        /// </exception>
        public static void RegisterDaoClassHelper(this IHandlebars handlebars)
        {
            ArgumentNullException.ThrowIfNull(handlebars);

            handlebars.RegisterHelper("Class.QuerySqlInheritanceChain",
                (_, arguments) => arguments.QuerySingle<IClass>("{{Class.QuerySqlInheritanceChain}}").QuerySqlInheritanceChain());

            handlebars.RegisterHelper("Class.QuerySqlColumnProperties",
                (_, arguments) => arguments.QuerySingle<IClass>("{{Class.QuerySqlColumnProperties}}").QuerySqlColumnProperties());

            handlebars.RegisterHelper("Class.QuerySqlLinkProperties",
                (_, arguments) => arguments.QuerySingle<IClass>("{{Class.QuerySqlLinkProperties}}").QuerySqlLinkProperties());

            handlebars.RegisterHelper("Class.QuerySqlReferenceProperties",
                (_, arguments) => arguments.QuerySingle<IClass>("{{Class.QuerySqlReferenceProperties}}").QuerySqlReferenceProperties());

            handlebars.RegisterHelper("Class.QuerySqlChainReferenceProperties",
                (_, arguments) => arguments.QuerySingle<IClass>("{{Class.QuerySqlChainReferenceProperties}}").QuerySqlChainReferenceProperties());

            handlebars.RegisterHelper("Class.QuerySqlChainRelationProperties",
                (_, arguments) => arguments.QuerySingle<IClass>("{{Class.QuerySqlChainRelationProperties}}").QuerySqlChainRelationProperties());

            handlebars.RegisterHelper("Class.QuerySqlUpdatableColumnProperties",
                (_, arguments) => arguments.QuerySingle<IClass>("{{Class.QuerySqlUpdatableColumnProperties}}").QuerySqlUpdatableColumnProperties());

            handlebars.RegisterHelper("Class.QuerySqlChainUpdatableRelationProperties",
                (_, arguments) => arguments.QuerySingle<IClass>("{{Class.QuerySqlChainUpdatableRelationProperties}}").QuerySqlChainUpdatableRelationProperties());

            handlebars.RegisterHelper("Class.QueryManagedTimestampsAssignedOnCreate",
                (_, arguments) => arguments.QuerySingle<IClass>("{{Class.QueryManagedTimestampsAssignedOnCreate}}").QueryManagedTimestampsAssignedOnCreate());

            handlebars.RegisterHelper("Class.QueryManagedTimestamps",
                (_, arguments) => arguments.QuerySingle<IClass>("{{Class.QueryManagedTimestamps}}").QueryManagedTimestamps());

            handlebars.RegisterHelper("Class.QueryIndexedProperties",
                (_, arguments) => arguments.QuerySingle<IClass>("{{Class.QueryIndexedProperties}}").QueryIndexedProperties());

            handlebars.RegisterHelper("Class.WriteSqlTableName", (writer, _, arguments) =>
            {
                var umlClass = arguments.QuerySingle<IClass>("{{Class.WriteSqlTableName}}");

                writer.WriteSafeString(umlClass.QuerySqlIdentifier());
            });

            handlebars.RegisterHelper("Class.WriteSqlRootTableName", (writer, _, arguments) =>
            {
                var umlClass = arguments.QuerySingle<IClass>("{{Class.WriteSqlRootTableName}}");

                writer.WriteSafeString(umlClass.QuerySqlRootClass().QuerySqlIdentifier());
            });
        }

        /// <summary>
        /// Registers the class helpers that describe how an element is stored in the SysML v2 schema of <c>SysML2.NET.Dal</c>, for element DAO generation.
        /// </summary>
        /// <param name="handlebars">
        /// The Handlebars environment in which the element DAO class helpers are registered.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="handlebars" /> is <see langword="null" />.
        /// </exception>
        public static void RegisterCoreDaoClassHelper(this IHandlebars handlebars)
        {
            ArgumentNullException.ThrowIfNull(handlebars);

            handlebars.RegisterHelper("Class.QueryStorageClasses",
                (_, arguments) => arguments.QuerySingle<IClass>("{{Class.QueryStorageClasses}}").QueryStorageClasses());

            handlebars.RegisterHelper("Class.QueryStoredScalarOwnProperties",
                (_, arguments) => arguments.QuerySingle<IClass>("{{Class.QueryStoredScalarOwnProperties}}").QueryStoredScalarOwnProperties());

            handlebars.RegisterHelper("Class.QueryStoredMultiOwnProperties",
                (_, arguments) => arguments.QuerySingle<IClass>("{{Class.QueryStoredMultiOwnProperties}}").QueryStoredMultiOwnProperties());

            handlebars.RegisterHelper("Class.QueryJsonExcludedProperties",
                (_, arguments) => arguments.QuerySingle<IClass>("{{Class.QueryJsonExcludedProperties}}").QueryJsonExcludedProperties());

            handlebars.RegisterHelper("Class.QueryWrittenScalarProperties", (_, arguments) =>
            {
                var (umlClass, storageClass) = arguments.QueryPair<IClass, IClass>("{{Class.QueryWrittenScalarProperties}}");

                return umlClass.QueryWrittenScalarProperties(storageClass);
            });

            handlebars.RegisterHelper("Class.QueryWrittenMultiProperties", (_, arguments) =>
            {
                var (umlClass, storageClass) = arguments.QueryPair<IClass, IClass>("{{Class.QueryWrittenMultiProperties}}");

                return umlClass.QueryWrittenMultiProperties(storageClass);
            });
        }

        /// <summary>
        /// Registers the class helpers that select the ownership, reference, required-part and managed-reference content of a generated service.
        /// </summary>
        /// <param name="handlebars">
        /// The Handlebars environment in which the service class helpers are registered.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="handlebars" /> is <see langword="null" />.
        /// </exception>
        public static void RegisterServiceClassHelper(this IHandlebars handlebars)
        {
            ArgumentNullException.ThrowIfNull(handlebars);

            handlebars.RegisterHelper("Class.QueryOwnerReferenceProperties",
                (_, arguments) => arguments.QuerySingle<IClass>("{{Class.QueryOwnerReferenceProperties}}").QueryOwnerReferenceProperties());

            handlebars.RegisterHelper("Class.QueryPartProperties",
                (_, arguments) => arguments.QuerySingle<IClass>("{{Class.QueryPartProperties}}").QueryPartProperties());

            handlebars.RegisterHelper("Class.QueryNonCompositionReferenceProperties",
                (_, arguments) => arguments.QuerySingle<IClass>("{{Class.QueryNonCompositionReferenceProperties}}").QueryNonCompositionReferenceProperties());

            handlebars.RegisterHelper("Class.QueryIntroducesRequiredOwner",
                (_, arguments) => arguments.QuerySingle<IClass>("{{Class.QueryIntroducesRequiredOwner}}").QueryIntroducesRequiredOwner());

            handlebars.RegisterHelper("Class.QueryRequiredPartProperties",
                (_, arguments) => arguments.QuerySingle<IClass>("{{Class.QueryRequiredPartProperties}}").QueryRequiredPartProperties());

            handlebars.RegisterHelper("Class.QueryManagedReferencesAssignedOnCreate",
                (_, arguments) => arguments.QuerySingle<IClass>("{{Class.QueryManagedReferencesAssignedOnCreate}}").QueryManagedReferencesAssignedOnCreate());

            handlebars.RegisterHelper("Class.QueryManagedReferencesAssignedOnUpdate",
                (_, arguments) => arguments.QuerySingle<IClass>("{{Class.QueryManagedReferencesAssignedOnUpdate}}").QueryManagedReferencesAssignedOnUpdate());
        }

        /// <summary>
        /// Queries the legal generated C# interface identifier for a UML class.
        /// </summary>
        /// <param name="umlClass">
        /// The UML class whose generated interface identifier is queried.
        /// </param>
        /// <returns>
        /// The legal generated C# interface identifier.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the UML class has no name.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Thrown when the generated name cannot be represented as a legal C# identifier.
        /// </exception>
        private static string QueryGeneratedInterfaceIdentifier(IClass umlClass)
        {
            if (string.IsNullOrWhiteSpace(umlClass.Name))
            {
                throw new InvalidOperationException($"Class '{umlClass.XmiId}' has no name.");
            }

            return ReservedCSharpNameMapper.Map($"I{umlClass.Name}");
        }
    }
}
