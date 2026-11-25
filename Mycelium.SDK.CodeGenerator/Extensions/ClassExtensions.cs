// ------------------------------------------------------------------------------------------------
//  <copyright file="ClassExtensions.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.CodeGenerator.Extensions
{
    using uml4net.Classification;
    using uml4net.Extensions;
    using uml4net.StructuredClassifiers;

    /// <summary>
    /// Provides artifact-specific queries for UML classes.
    /// </summary>
    public static class ClassExtensions
    {
        /// <summary>
        /// Deduplicates and deterministically orders resolved direct UML generalizations.
        /// </summary>
        /// <param name="umlClass">
        /// The UML class whose direct generalizations are queried.
        /// </param>
        /// <returns>
        /// The distinct direct UML classes in deterministic order.
        /// </returns>
        private static IClass[] QueryDirectGeneralizations(IClass umlClass)
        {
            return umlClass.SuperClass
                .GroupBy(generalClass => generalClass.XmiId, StringComparer.Ordinal)
                .Select(group => group.First())
                .OrderBy(generalClass => generalClass.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(generalClass => generalClass.Name, StringComparer.Ordinal)
                .ThenBy(generalClass => generalClass.XmiId, StringComparer.Ordinal)
                .ToArray();
        }

        /// <summary>
        /// Removes the properties whose value a class derives.
        /// </summary>
        /// <param name="properties">
        /// The stored properties to filter.
        /// </param>
        /// <param name="umlClass">
        /// The class whose derived redefinitions are removed.
        /// </param>
        /// <returns>
        /// The properties the class stores, in their order.
        /// </returns>
        private static IProperty[] ExceptDerived(IEnumerable<IProperty> properties, IClass umlClass)
        {
            return properties
                .Where(property => !property.QueryIsDerivedByRedefinition(umlClass))
                .ToArray();
        }

        /// <summary>
        /// Determines whether a property belongs to the generated DTO contract.
        /// </summary>
        /// <param name="property">
        /// The UML property to evaluate.
        /// </param>
        /// <returns>
        /// <see langword="true" /> when the property is neither derived nor a
        /// derived union; otherwise, <see langword="false" />.
        /// </returns>
        private static bool IsDtoProperty(IProperty property) => !property.IsDerived && !property.IsDerivedUnion;

        /// <summary>
        /// Removes duplicate properties and orders them deterministically for generation.
        /// </summary>
        /// <param name="properties">
        /// The properties to deduplicate and order.
        /// </param>
        /// <returns>
        /// The deterministically ordered properties.
        /// </returns>
        private static IEnumerable<IProperty> OrderProperties(IEnumerable<IProperty> properties)
        {
            var propertyIds = new HashSet<string>(StringComparer.Ordinal);

            var distinctProperties = properties
                .Where(property => propertyIds.Add(property.XmiId))
                .ToArray();

            return distinctProperties
                .OrderBy(property => string.Equals(property.Name, "id", StringComparison.OrdinalIgnoreCase) ? 0 : 1)
                .ThenBy(property => property.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(property => property.Name, StringComparer.Ordinal)
                .ThenBy(property => property.XmiId, StringComparer.Ordinal);
        }

        /// <param name="umlClass">
        /// The UML class that is queried.
        /// </param>
        extension(IClass umlClass)
        {
            /// <summary>
            /// Queries the named references declared directly by the class for relational SQL storage.
            /// </summary>
            /// <returns>
            /// The non-derived class-typed properties, including scalar and collection references,
            /// deduplicated by XMI identifier and deterministically ordered.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the class is <see langword="null" />.
            /// </exception>
            public IReadOnlyList<IProperty> QuerySqlReferenceProperties()
            {
                ArgumentNullException.ThrowIfNull(umlClass);

                return OrderProperties(umlClass.OwnedAttribute.Where(property =>
                        property.Type is IClass && !string.IsNullOrWhiteSpace(property.Name) && !property.IsDerived && !property.IsDerivedUnion))
                    .ToArray();
            }

            /// <summary>
            /// Queries the scalar references declared directly by the class that are stored as UUID columns of its SQL table.
            /// </summary>
            /// <returns>
            /// The single-valued SQL reference properties, in the deterministic order of <c>QuerySqlReferenceProperties</c>.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the class is <see langword="null" />.
            /// </exception>
            public IReadOnlyList<IProperty> QuerySqlColumnProperties()
            {
                ArgumentNullException.ThrowIfNull(umlClass);

                return umlClass.QuerySqlReferenceProperties()
                    .Where(property => !property.QueryIsEnumerable())
                    .ToArray();
            }

            /// <summary>
            /// Queries the collections declared directly by the class that are stored in their own SQL link tables.
            /// </summary>
            /// <returns>
            /// The many-valued SQL reference properties without an eligible scalar opposite, in the deterministic order of
            /// <c>QuerySqlReferenceProperties</c>.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the class is <see langword="null" />.
            /// </exception>
            public IReadOnlyList<IProperty> QuerySqlLinkProperties()
            {
                ArgumentNullException.ThrowIfNull(umlClass);

                return umlClass.QuerySqlReferenceProperties()
                    .Where(property => property.QuerySqlRequiresLinkTable())
                    .ToArray();
            }

            /// <summary>
            /// Queries the class and its ancestors in the order their SQL table rows are inserted, from the root down to the class.
            /// </summary>
            /// <returns>
            /// The single-inheritance chain from the root class to this class, both included.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the class is <see langword="null" />.
            /// </exception>
            public IReadOnlyList<IClass> QuerySqlInheritanceChain()
            {
                ArgumentNullException.ThrowIfNull(umlClass);

                return umlClass.QueryAllGeneralClassifiers()
                    .OfType<IClass>()
                    .Reverse()
                    .ToArray();
            }

            /// <summary>
            /// Queries every SQL reference property of the class and its ancestors, which the DAO keeps out of the stored JSON document.
            /// </summary>
            /// <returns>
            /// The SQL reference properties of each class of the inheritance chain, from the root down to the class.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the class is <see langword="null" />.
            /// </exception>
            public IReadOnlyList<IProperty> QuerySqlChainReferenceProperties()
            {
                ArgumentNullException.ThrowIfNull(umlClass);

                return umlClass.QuerySqlInheritanceChain()
                    .SelectMany(chainClass => chainClass.QuerySqlReferenceProperties())
                    .ToArray();
            }

            /// <summary>
            /// Queries every reference of the class and its ancestors that the class's DAO writes relationally: the scalar reference columns and the
            /// link-table collections. Collections stored through a scalar opposite are excluded, because the DAO of the opposite class writes them.
            /// </summary>
            /// <returns>
            /// The scalar column and link-table properties of each class of the inheritance chain, from the root down to the class; empty when the
            /// DAO has no relational state to update.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the class is <see langword="null" />.
            /// </exception>
            public IReadOnlyList<IProperty> QuerySqlChainRelationProperties()
            {
                ArgumentNullException.ThrowIfNull(umlClass);

                return umlClass.QuerySqlInheritanceChain()
                    .SelectMany(chainClass => chainClass.QuerySqlColumnProperties().Concat(chainClass.QuerySqlLinkProperties()))
                    .ToArray();
            }

            /// <summary>
            /// Queries the scalar reference columns declared directly by the class that an update writes: every column except those of managed
            /// references assigned on creation only, which keep their stored value.
            /// </summary>
            /// <returns>
            /// The updatable column properties, in the deterministic order of <c>QuerySqlColumnProperties</c>.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the class is <see langword="null" />.
            /// </exception>
            public IReadOnlyList<IProperty> QuerySqlUpdatableColumnProperties()
            {
                ArgumentNullException.ThrowIfNull(umlClass);

                return umlClass.QuerySqlColumnProperties()
                    .Where(property => !property.QueryIsAssignedOnCreateOnly())
                    .ToArray();
            }

            /// <summary>
            /// Queries every reference of the class and its ancestors that the class's DAO writes relationally on update: the updatable scalar
            /// reference columns and the link-table collections.
            /// </summary>
            /// <returns>
            /// The updatable column and link-table properties of each class of the inheritance chain, from the root down to the class; empty when
            /// an update has no relational state to write.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the class is <see langword="null" />.
            /// </exception>
            public IReadOnlyList<IProperty> QuerySqlChainUpdatableRelationProperties()
            {
                ArgumentNullException.ThrowIfNull(umlClass);

                return umlClass.QuerySqlInheritanceChain()
                    .SelectMany(chainClass => chainClass.QuerySqlUpdatableColumnProperties().Concat(chainClass.QuerySqlLinkProperties()))
                    .ToArray();
            }

            /// <summary>
            /// Queries the managed values of the class and its ancestors that are stored in the JSON document and assigned on creation only, so
            /// that an update keeps their stored value.
            /// </summary>
            /// <returns>
            /// The non-reference managed properties assigned on creation only, deduplicated and deterministically ordered.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the class is <see langword="null" />.
            /// </exception>
            public IReadOnlyList<IProperty> QuerySqlChainPreservedValueProperties()
            {
                ArgumentNullException.ThrowIfNull(umlClass);

                return umlClass.QueryDtoImplementationProperties()
                    .Where(property => property.Type is not IClass && property.QueryIsAssignedOnCreateOnly())
                    .ToArray();
            }

            /// <summary>
            /// Queries the managed properties of the class and its ancestors that the server assigns when an object is created.
            /// </summary>
            /// <returns>
            /// The managed properties whose <c>onAction</c> includes <c>OnCreate</c>, deduplicated and deterministically ordered.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the class is <see langword="null" />.
            /// </exception>
            public IReadOnlyList<IProperty> QueryManagedPropertiesAssignedOnCreate()
            {
                ArgumentNullException.ThrowIfNull(umlClass);

                return umlClass.QueryDtoImplementationProperties()
                    .Where(property => property.QueryIsAssignedOnCreate())
                    .ToArray();
            }

            /// <summary>
            /// Queries the managed properties of the class and its ancestors that the server assigns when an object is updated.
            /// </summary>
            /// <returns>
            /// The managed properties whose <c>onAction</c> includes <c>OnUpdate</c>, deduplicated and deterministically ordered.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the class is <see langword="null" />.
            /// </exception>
            public IReadOnlyList<IProperty> QueryManagedPropertiesAssignedOnUpdate()
            {
                ArgumentNullException.ThrowIfNull(umlClass);

                return umlClass.QueryDtoImplementationProperties()
                    .Where(property => property.QueryIsAssignedOnUpdate())
                    .ToArray();
            }

            /// <summary>
            /// Queries the root class of the inheritance chain, whose table holds the identity, discriminator and JSON document of every object.
            /// </summary>
            /// <returns>
            /// The single ancestor without a parent, or the class itself when it has no parent.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the class is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when the class's ancestors do not lead to exactly one class without a parent.
            /// </exception>
            public IClass QuerySqlRootClass()
            {
                ArgumentNullException.ThrowIfNull(umlClass);

                var roots = umlClass.QueryAllGeneralClassifiers()
                    .OfType<IClass>()
                    .Where(ancestor => ancestor.Generalization.Count == 0)
                    .DistinctBy(ancestor => ancestor.XmiId, StringComparer.Ordinal)
                    .ToArray();

                return roots.Length == 1
                    ? roots[0]
                    : throw new InvalidOperationException(
                        $"Class '{umlClass.Name}' must lead to exactly one root class, but its ancestors lead to {roots.Length}: " +
                        $"{string.Join(", ", roots.Select(root => root.Name))}.");
            }

            /// <summary>
            /// Queries the names of every parameter that the class's DAO sends, failing when two of them would be the same.
            /// </summary>
            /// <returns>
            /// The identity, identifier-list, discriminator and document parameter names, followed by the scalar reference column and link-table collection parameter
            /// names of the inheritance chain, from the root down to the class.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the class is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when two parameters of the DAO would have the same name; the message names both model elements.
            /// </exception>
            public IReadOnlyList<string> QuerySqlParameterNames()
            {
                ArgumentNullException.ThrowIfNull(umlClass);

                (string Name, string Element)[] fixedParameters =
                [
                    (NamedElementExtensions.SqlIdentityColumnName, "the identity"),
                    (NamedElementExtensions.SqlIdentitiesParameterName, "the identifier list"),
                    (NamedElementExtensions.SqlClassKindColumnName, "the discriminator"),
                    (NamedElementExtensions.SqlDataColumnName, "the JSON document")
                ];

                var referenceParameters = umlClass.QuerySqlChainRelationProperties()
                    .Select(property => (Name: property.QuerySqlParameterName(), Element: $"property '{((IClass)property.Owner).Name}.{property.Name}'"));

                var parameters = fixedParameters.Concat(referenceParameters).ToArray();

                var collision = parameters.GroupBy(parameter => parameter.Name, StringComparer.Ordinal)
                    .Select(group => group.ToArray())
                    .FirstOrDefault(group => group.Length > 1);

                if (collision != null)
                {
                    throw new InvalidOperationException(
                        $"The DAO parameter '{collision[0].Name}' of class '{umlClass.Name}' is generated for both {collision[0].Element} and {collision[1].Element}. " +
                        "Rename one of them in the model; the generator does not add disambiguating suffixes.");
                }

                return [.. parameters.Select(parameter => parameter.Name)];
            }

            /// <summary>
            /// Queries the properties declared directly by the class.
            /// </summary>
            /// <returns>
            /// The directly owned properties, deduplicated and deterministically ordered.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the class is <see langword="null" />.
            /// </exception>
            public IReadOnlyList<IProperty> QueryDtoInterfaceProperties()
            {
                ArgumentNullException.ThrowIfNull(umlClass);

                return OrderProperties(umlClass.OwnedAttribute.Where(IsDtoProperty))
                    .ToArray();
            }

            /// <summary>
            /// Queries the properties declared directly by the class for the POCO interface contract.
            /// </summary>
            /// <returns>
            /// The directly owned POCO properties, deduplicated and deterministically ordered.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the class is <see langword="null" />.
            /// </exception>
            public IReadOnlyList<IProperty> QueryPocoInterfaceProperties()
            {
                ArgumentNullException.ThrowIfNull(umlClass);

                return OrderProperties(umlClass.OwnedAttribute)
                    .ToArray();
            }

            /// <summary>
            /// Queries every property that a concrete DTO implementation must
            /// implement, including inherited properties.
            /// </summary>
            /// <returns>
            /// The direct and inherited properties, deduplicated and deterministically ordered.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the class is <see langword="null" />.
            /// </exception>
            public IReadOnlyList<IProperty> QueryDtoImplementationProperties()
            {
                ArgumentNullException.ThrowIfNull(umlClass);

                return OrderProperties(umlClass.QueryAllProperties()
                    .Where(IsDtoProperty))
                    .ToArray();
            }

            /// <summary>
            /// Queries every property that a concrete POCO implementation must implement, including inherited
            /// properties.
            /// </summary>
            /// <returns>
            /// The complete direct and inherited POCO property contract, deduplicated and deterministically
            /// ordered.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the class is <see langword="null" />.
            /// </exception>
            public IReadOnlyList<IProperty> QueryPocoImplementationProperties()
            {
                ArgumentNullException.ThrowIfNull(umlClass);

                return OrderProperties(umlClass.QueryAllProperties())
                    .ToArray();
            }

            /// <summary>
            /// Queries the direct UML generalizations used for generated interface inheritance.
            /// </summary>
            /// <returns>
            /// The distinct direct generalizations in deterministic order.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the class is <see langword="null" />.
            /// </exception>
            public IReadOnlyList<IClass> QueryGeneralizations()
            {
                ArgumentNullException.ThrowIfNull(umlClass);

                return QueryDirectGeneralizations(umlClass);
            }

            /// <summary>
            /// Queries the non-derived attributes of a class and of its generalizations.
            /// </summary>
            /// <returns>
            /// The attributes in declaration order, own attributes before inherited ones.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the class is <see langword="null" />.
            /// </exception>
            public IEnumerable<IProperty> QueryNonDerivedAttributes()
            {
                ArgumentNullException.ThrowIfNull(umlClass);

                return umlClass.OwnedAttribute
                    .Where(property => !property.IsDerived)
                    .Concat(umlClass.Generalization
                        .Select(generalization => generalization.General)
                        .OfType<IClass>()
                        .SelectMany(general => general.QueryNonDerivedAttributes()));
            }

            /// <summary>
            /// Queries a non-derived attribute of a class or of its generalizations, the most specific declaration first.
            /// </summary>
            /// <param name="attributeName">
            /// The attribute name.
            /// </param>
            /// <returns>
            /// The attribute, or <see langword="null" /> when the class declares none by that name.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the class is <see langword="null" />.
            /// </exception>
            public IProperty QueryNonDerivedAttribute(string attributeName)
            {
                ArgumentNullException.ThrowIfNull(umlClass);

                return umlClass.QueryNonDerivedAttributes().FirstOrDefault(property => string.Equals(property.Name, attributeName, StringComparison.Ordinal));
            }

            /// <summary>
            /// Queries the stored properties the class declares itself, which the SysML v2 schema of <c>SysML2.NET.Dal</c> gives a column or link table.
            /// </summary>
            /// <returns>
            /// The non-derived properties of the class that none of its direct generalizations carries, without same-name redefinitions, ordered by name.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the class is <see langword="null" />.
            /// </exception>
            /// <remarks>
            /// The properties are not read from <c>OwnedAttribute</c>, because an association end such as <c>Membership::memberElement</c> is owned by its association.
            /// </remarks>
            public IReadOnlyList<IProperty> QueryStoredOwnProperties()
            {
                ArgumentNullException.ThrowIfNull(umlClass);

                return umlClass.QueryIntroducedNonDerivedProperties()
                    .OrderBy(property => property.Name, StringComparer.Ordinal)
                    .ToArray();
            }

            /// <summary>
            /// Queries the single-valued stored properties the class declares itself, which are the columns of its version table.
            /// </summary>
            /// <returns>
            /// The single-valued properties of <c>QueryStoredOwnProperties</c>, in its order.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the class is <see langword="null" />.
            /// </exception>
            public IReadOnlyList<IProperty> QueryStoredScalarOwnProperties()
            {
                ArgumentNullException.ThrowIfNull(umlClass);

                return umlClass.QueryStoredOwnProperties()
                    .Where(property => !property.QueryIsEnumerable())
                    .ToArray();
            }

            /// <summary>
            /// Queries the multi-valued stored properties the class declares itself, each of which is stored in an ordered link table.
            /// </summary>
            /// <returns>
            /// The multi-valued properties of <c>QueryStoredOwnProperties</c>, in its order.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the class is <see langword="null" />.
            /// </exception>
            public IReadOnlyList<IProperty> QueryStoredMultiOwnProperties()
            {
                ArgumentNullException.ThrowIfNull(umlClass);

                return umlClass.QueryStoredOwnProperties()
                    .Where(property => property.QueryIsEnumerable())
                    .ToArray();
            }

            /// <summary>
            /// Queries the classes, among the class and its generalizations, that declare stored properties of an instance of the class.
            /// </summary>
            /// <returns>
            /// The classes with stored properties of their own, the root class first, then from the shallowest to the deepest and by name.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the class is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when the root class of the class declares no stored property, so that a version of it would have no core row.
            /// </exception>
            public IReadOnlyList<IClass> QueryStorageClasses()
            {
                ArgumentNullException.ThrowIfNull(umlClass);

                var storageClasses = umlClass.QueryAllGeneralClassifiers()
                    .OfType<IClass>()
                    .Append(umlClass)
                    .DistinctBy(storageClass => storageClass.XmiId, StringComparer.Ordinal)
                    .Where(storageClass => storageClass.QueryStoredOwnProperties().Count != 0)
                    .OrderBy(storageClass => storageClass.QueryAllGeneralClassifiers().Count)
                    .ThenBy(storageClass => storageClass.Name, StringComparer.Ordinal)
                    .ToArray();

                return storageClasses.Length != 0 && storageClasses[0].Generalization.Count == 0
                    ? storageClasses
                    : throw new InvalidOperationException($"The root class of '{umlClass.Describe()}' declares no stored property, so a version of it has no core row.");
            }

            /// <summary>
            /// Queries the single-valued properties an instance of the class stores in the version table of one of its storage classes.
            /// </summary>
            /// <param name="storageClass">
            /// The class of <c>QueryStorageClasses</c> whose version table is written.
            /// </param>
            /// <returns>
            /// The <c>QueryStoredScalarOwnProperties</c> of <paramref name="storageClass" /> whose value the class does not derive, in their order.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the class or <paramref name="storageClass" /> is <see langword="null" />.
            /// </exception>
            public IReadOnlyList<IProperty> QueryWrittenScalarProperties(IClass storageClass)
            {
                ArgumentNullException.ThrowIfNull(umlClass);
                ArgumentNullException.ThrowIfNull(storageClass);

                return ExceptDerived(storageClass.QueryStoredScalarOwnProperties(), umlClass);
            }

            /// <summary>
            /// Queries the multi-valued properties an instance of the class stores in the link tables of one of its storage classes.
            /// </summary>
            /// <param name="storageClass">
            /// The class of <c>QueryStorageClasses</c> whose link tables are written.
            /// </param>
            /// <returns>
            /// The <c>QueryStoredMultiOwnProperties</c> of <paramref name="storageClass" /> whose value the class does not derive, in their order.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the class or <paramref name="storageClass" /> is <see langword="null" />.
            /// </exception>
            public IReadOnlyList<IProperty> QueryWrittenMultiProperties(IClass storageClass)
            {
                ArgumentNullException.ThrowIfNull(umlClass);
                ArgumentNullException.ThrowIfNull(storageClass);

                return ExceptDerived(storageClass.QueryStoredMultiOwnProperties(), umlClass);
            }

            /// <summary>
            /// Queries the stored properties of an instance of the class that its stored JSON document must not hold: every reference, which the
            /// relations hold, and every property whose value the class derives.
            /// </summary>
            /// <returns>
            /// The matching properties declared by the classes of <c>QueryStorageClasses</c>, one per name, ordered by name.
            /// </returns>
            /// <exception cref="ArgumentNullException">
            /// Thrown when the class is <see langword="null" />.
            /// </exception>
            /// <exception cref="InvalidOperationException">
            /// Thrown when the root class of the class declares no stored property.
            /// </exception>
            public IReadOnlyList<IProperty> QueryJsonExcludedProperties()
            {
                ArgumentNullException.ThrowIfNull(umlClass);

                return umlClass.QueryStorageClasses()
                    .SelectMany(storageClass => storageClass.QueryStoredOwnProperties())
                    .Where(property => property.QueryIsReferenceType() || property.QueryIsDerivedByRedefinition(umlClass))
                    .DistinctBy(property => property.Name, StringComparer.Ordinal)
                    .OrderBy(property => property.Name, StringComparer.Ordinal)
                    .ToArray();
            }
        }
    }
}
