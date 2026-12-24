// ------------------------------------------------------------------------------------------------
//  <copyright file="PropertyHelper.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.CodeGenerator.HandleBarHelpers
{
    using System.Globalization;
    using System.Text;

    using HandlebarsDotNet;

    using Mycelium.SDK.CodeGenerator.Extensions;

    using uml4net.Classification;
    using uml4net.Extensions;
    using uml4net.SimpleClassifiers;
    using uml4net.StructuredClassifiers;

    /// <summary>
    /// Provides Handlebars support for UML properties used to generate DTOs, POCOs,
    /// JSON serializers, MessagePack formatters, DTO validators and DAOs.
    /// </summary>
    public static class PropertyHelper
    {
        /// <summary>
        /// The mapped C# type name of a dictionary with string keys and values.
        /// </summary>
        internal const string StringDictionaryTypeName = "Dictionary<string,string>";

        /// <summary>
        /// The generated statement that writes a MessagePack nil value.
        /// </summary>
        private const string MessagePackWriteNilStatement = "writer.WriteNil();";

        /// <summary>
        /// The generated condition that reads a MessagePack nil value.
        /// </summary>
        private const string MessagePackTryReadNilCondition = "if (reader.TryReadNil())";

        /// <summary>
        /// Registers the DTO property helpers.
        /// </summary>
        /// <param name="handlebars">
        /// The Handlebars environment in which the DTO property helpers are registered.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="handlebars" /> is <see langword="null" />.
        /// </exception>
        public static void RegisterDtoPropertyHelper(this IHandlebars handlebars)
        {
            ArgumentNullException.ThrowIfNull(handlebars);

            handlebars.RegisterHelper("Property.WriteDtoInterfaceDeclaration", (writer, _, arguments) =>
            {
                var property = arguments.QuerySingle<IProperty>("{{Property.WriteDtoInterfaceDeclaration}}");

                writer.WriteSafeString($"{property.QueryDtoTypeName()} " + $"{property.QueryPropertyName()} {QueryAccessors(property)}");
            });

            handlebars.RegisterHelper("Property.WriteDtoImplementationDeclaration", (writer, _, arguments) =>
            {
                var property = arguments.QuerySingle<IProperty>("{{Property.WriteDtoImplementationDeclaration}}");
                var propertyTypeName = property.QueryDtoTypeName();
                var collectionInitializer = QueryCollectionInitializer(property, propertyTypeName);

                writer.WriteSafeString($"public {propertyTypeName} " + $"{property.QueryPropertyName()} {QueryAccessors(property)}" + collectionInitializer);
            });
        }

        /// <summary>
        /// Registers the JSON serializer property helpers independently of the DTO
        /// and POCO declaration helpers.
        /// </summary>
        /// <param name="handlebars">
        /// The Handlebars environment in which the JSON serializer helpers are registered.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="handlebars" /> is <see langword="null" />.
        /// </exception>
        public static void RegisterJsonSerializerPropertyHelper(this IHandlebars handlebars)
        {
            ArgumentNullException.ThrowIfNull(handlebars);

            handlebars.RegisterHelper("Property.QueryIsIdentifier", (_, arguments) =>
            {
                var property = arguments.QuerySingle<IProperty>("{{Property.QueryIsIdentifier}}");

                return string.Equals(property.Name, "id", StringComparison.Ordinal) && string.Equals(property.QueryDtoTypeName(), "Guid", StringComparison.Ordinal);
            });

            handlebars.RegisterHelper("Property.QueryIsStringDictionary", (_, arguments) =>
            {
                var property = arguments.QuerySingle<IProperty>("{{Property.QueryIsStringDictionary}}");

                return string.Equals(property.QueryDtoTypeName(), StringDictionaryTypeName, StringComparison.Ordinal);
            });

            handlebars.RegisterHelper("Property.WritePropertyName", (writer, _, arguments) =>
            {
                var property = arguments.QuerySingle<IProperty>("{{Property.WritePropertyName}}");

                writer.WriteSafeString(property.QueryPropertyName());
            });
        }

        /// <summary>
        /// Registers MessagePack property-rendering helpers independently of the DTO, POCO, and
        /// JSON helpers.
        /// </summary>
        /// <param name="handlebars">
        /// The Handlebars environment in which the MessagePack property helpers are registered.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="handlebars" /> is <see langword="null" />.
        /// </exception>
        public static void RegisterMessagePackFormatterPropertyHelper(this IHandlebars handlebars)
        {
            ArgumentNullException.ThrowIfNull(handlebars);

            handlebars.RegisterHelper("Property.WriteMessagePackSerialization", (writer, _, arguments) =>
            {
                var property = arguments.QuerySingle<IProperty>("{{Property.WriteMessagePackSerialization}}");

                writer.WriteSafeString(RenderMessagePackSerialization(property));
            });

            handlebars.RegisterHelper("Property.WriteMessagePackDeserialization", (writer, _, arguments) =>
            {
                var property = arguments.QuerySingle<IProperty>("{{Property.WriteMessagePackDeserialization}}");

                writer.WriteSafeString(RenderMessagePackDeserialization(property));
            });
        }

        /// <summary>
        /// Registers DTO validation rule rendering independently of the other property helpers.
        /// </summary>
        /// <param name="handlebars">
        /// The Handlebars environment in which the DTO validation helper is registered.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="handlebars" /> is <see langword="null" />.
        /// </exception>
        public static void RegisterDtoValidatorPropertyHelper(this IHandlebars handlebars)
        {
            ArgumentNullException.ThrowIfNull(handlebars);

            handlebars.RegisterHelper("Property.WriteDtoValidationRules", (writer, _, arguments) =>
            {
                var property = arguments.QuerySingle<IProperty>("{{Property.WriteDtoValidationRules}}");

                writer.WriteSafeString(RenderDtoValidationRules(property));
            });
        }

        /// <summary>
        /// Registers the POCO property helpers independently of the DTO property helpers.
        /// </summary>
        /// <param name="handlebars">
        /// The Handlebars environment in which the POCO property helpers are registered.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="handlebars" /> is <see langword="null" />.
        /// </exception>
        public static void RegisterPocoPropertyHelper(this IHandlebars handlebars)
        {
            ArgumentNullException.ThrowIfNull(handlebars);

            handlebars.RegisterHelper("Property.WritePocoInterfaceDeclaration", (writer, _, arguments) =>
            {
                var property = arguments.QuerySingle<IProperty>("{{Property.WritePocoInterfaceDeclaration}}");

                writer.WriteSafeString($"{property.QueryPocoTypeName()} " + $"{property.QueryPropertyName()} {QueryAccessors(property)}");
            });

            handlebars.RegisterHelper("Property.WritePocoImplementationDeclaration", (writer, _, arguments) =>
            {
                var property = arguments.QuerySingle<IProperty>("{{Property.WritePocoImplementationDeclaration}}");
                var propertyTypeName = property.QueryPocoTypeName();
                var propertyName = property.QueryPropertyName();

                writer.WriteSafeString($"public {propertyTypeName} {propertyName} " + QueryPocoImplementationSuffix(property, propertyName, propertyTypeName));
            });
        }

        /// <summary>
        /// Registers the property helpers that describe how a reference is stored in the PostgreSQL schema, for DAO generation.
        /// </summary>
        /// <param name="handlebars">
        /// The Handlebars environment in which the DAO property helpers are registered.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="handlebars" /> is <see langword="null" />.
        /// </exception>
        public static void RegisterDaoPropertyHelper(this IHandlebars handlebars)
        {
            ArgumentNullException.ThrowIfNull(handlebars);

            handlebars.RegisterHelper("Property.QuerySqlLinkHasPosition",
                (_, arguments) => arguments.QuerySingle<IProperty>("{{Property.QuerySqlLinkHasPosition}}").QuerySqlLinkHasPosition());

            handlebars.RegisterHelper("Property.WriteSqlColumnName", (writer, _, arguments) =>
            {
                var property = arguments.QuerySingle<IProperty>("{{Property.WriteSqlColumnName}}");

                writer.WriteSafeString(property.QuerySqlIdentifier());
            });

            handlebars.RegisterHelper("Property.QuerySqlRequiresLinkTable",
                (_, arguments) => arguments.QuerySingle<IProperty>("{{Property.QuerySqlRequiresLinkTable}}").QuerySqlRequiresLinkTable());

            handlebars.RegisterHelper("Property.QueryIsAssignedOnUpdate",
                (_, arguments) => arguments.QuerySingle<IProperty>("{{Property.QueryIsAssignedOnUpdate}}").QueryIsAssignedOnUpdate());

            handlebars.RegisterHelper("Property.QueryIsAssignedTimestamp",
                (_, arguments) => arguments.QuerySingle<IProperty>("{{Property.QueryIsAssignedTimestamp}}").QueryIsAssignedTimestamp());

            handlebars.RegisterHelper("Property.WriteSqlLinkTableName", (writer, _, arguments) =>
            {
                var property = arguments.QuerySingle<IProperty>("{{Property.WriteSqlLinkTableName}}");

                writer.WriteSafeString(property.QuerySqlLinkTableName());
            });

            handlebars.RegisterHelper("Property.WriteSqlParameterName", (writer, _, arguments) =>
            {
                var property = arguments.QuerySingle<IProperty>("{{Property.WriteSqlParameterName}}");

                writer.WriteSafeString(property.QuerySqlParameterName());
            });

            handlebars.RegisterHelper("Property.WriteSqlOppositeTableName", (writer, _, arguments) =>
            {
                var property = arguments.QuerySingle<IProperty>("{{Property.WriteSqlOppositeTableName}}");

                writer.WriteSafeString(((IClass)QuerySqlOpposite(property).Owner).QuerySqlIdentifier());
            });

            handlebars.RegisterHelper("Property.WriteSqlOppositeColumnName", (writer, _, arguments) =>
            {
                var property = arguments.QuerySingle<IProperty>("{{Property.WriteSqlOppositeColumnName}}");

                writer.WriteSafeString(QuerySqlOpposite(property).QuerySqlIdentifier());
            });
        }

        /// <summary>
        /// Registers the property helpers that describe how a stored value is held in the SysML v2 schema of <c>SysML2.NET.Dal</c>, for element DAO generation.
        /// </summary>
        /// <param name="handlebars">
        /// The Handlebars environment in which the element DAO property helpers are registered.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="handlebars" /> is <see langword="null" />.
        /// </exception>
        public static void RegisterCoreDaoPropertyHelper(this IHandlebars handlebars)
        {
            ArgumentNullException.ThrowIfNull(handlebars);

            handlebars.RegisterHelper("Property.WritePostgreSqlTypeName", (writer, _, arguments) =>
            {
                var property = arguments.QuerySingle<IProperty>("{{Property.WritePostgreSqlTypeName}}");

                writer.WriteSafeString(property.QueryPostgreSqlTypeName());
            });
        }

        /// <summary>
        /// Registers the property helpers that describe the parts a generated service creates for its required composite properties.
        /// </summary>
        /// <param name="handlebars">
        /// The Handlebars environment in which the service property helpers are registered.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="handlebars" /> is <see langword="null" />.
        /// </exception>
        public static void RegisterServicePropertyHelper(this IHandlebars handlebars)
        {
            ArgumentNullException.ThrowIfNull(handlebars);

            handlebars.RegisterHelper("Property.QueryCreatedPartOwnerReference",
                (_, arguments) => arguments.QuerySingle<IProperty>("{{Property.QueryCreatedPartOwnerReference}}").QueryCreatedPartOwnerReference());

            handlebars.RegisterHelper("Property.QueryCreatedPartValueProperties",
                (_, arguments) => arguments.QuerySingle<IProperty>("{{Property.QueryCreatedPartValueProperties}}").QueryCreatedPartValueProperties());

            handlebars.RegisterHelper("Property.WriteCreatedPartValue", (writer, _, arguments) =>
            {
                var property = arguments.QuerySingle<IProperty>("{{Property.WriteCreatedPartValue}}");

                writer.WriteSafeString(property.QueryCreatedPartValue());
            });
        }

        /// <summary>
        /// Renders local DTO data-validation rules from the property's mapped type and modeled multiplicity. A «managed» property, whose value the
        /// server sets, is excluded from data validation and receives no rule.
        /// </summary>
        /// <param name="property">
        /// The property whose multiplicity and represented values are validated.
        /// </param>
        /// <returns>
        /// The generated FluentValidation statements, or an empty string when no rule is required or the property is managed.
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="property" /> is <see langword="null" />.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the property has no name or its DTO type is unresolved, unsupported, or unnamed.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Thrown when a property or enumeration name cannot be represented as a legal C# identifier.
        /// </exception>
        private static string RenderDtoValidationRules(IProperty property)
        {
            ArgumentNullException.ThrowIfNull(property);

            _ = property.QueryDtoTypeName();

            if (property.QueryIsManaged())
            {
                return string.Empty;
            }

            var builder = new StringBuilder();
            var propertyName = property.QueryPropertyName();
            var lower = property.Lower;
            var upper = property.QueryUpperValue();
            var primitiveTypeName = property.Type is IPrimitiveType primitiveType ? primitiveType.QueryCSharpTypeName() : null;
            var isString = primitiveTypeName == "string";
            var isReferencePrimitive = primitiveTypeName is "Uri" or StringDictionaryTypeName;
            var rule = $"this.RuleFor(dto => dto.{propertyName})";

            if (property.QueryIsEnumerable())
            {
                if (lower > 0)
                {
                    AppendLine(builder, 0, $"{rule}.Must(value => (value?.Count ?? 0) >= {lower.ToString(CultureInfo.InvariantCulture)});");
                }

                if (upper != int.MaxValue)
                {
                    AppendLine(builder, 0, $"{rule}.Must(value => (value?.Count ?? 0) <= {upper.ToString(CultureInfo.InvariantCulture)});");
                }

                var itemRule = $"this.RuleForEach(dto => dto.{propertyName})";

                if (isString)
                {
                    AppendLine(builder, 0, $"{itemRule}.Must(value => !string.IsNullOrWhiteSpace(value));");
                }
                else if (property.Type is IClass)
                {
                    AppendLine(builder, 0, $"{itemRule}.NotEmpty();");
                }
                else if (isReferencePrimitive)
                {
                    AppendLine(builder, 0, $"{itemRule}.NotNull();");
                }

                return builder.ToString();
            }

            if (upper == 0)
            {
                AppendLine(builder, 0, $"{rule}.Null();");

                return builder.ToString();
            }

            if (isString)
            {
                var predicate = lower == 0 ? "value == null || !string.IsNullOrWhiteSpace(value)" : "!string.IsNullOrWhiteSpace(value)";

                AppendLine(builder, 0, $"{rule}.Must(value => {predicate});");
            }
            else if (property.Type is IClass)
            {
                AppendLine(builder, 0, lower == 0 ? $"{rule}.Must(value => !value.HasValue || value.Value != Guid.Empty);" : $"{rule}.NotEmpty();");
            }
            else if (primitiveTypeName == "Guid" && lower == 1)
            {
                AppendLine(builder, 0, $"{rule}.NotEmpty();");
            }
            else if (isReferencePrimitive && lower > 0)
            {
                AppendLine(builder, 0, $"{rule}.NotNull();");
            }

            return builder.ToString();
        }

        /// <summary>Identifies the nested formatter used by a DTO property, or null for a native buffer operation.</summary>
        /// <param name="property">The modeled property.</param>
        /// <returns>The C# type resolved during formatter initialization.</returns>
        internal static string QueryMessagePackFormatterType(IProperty property)
        {
            return property.Type switch
            {
                IClass => "Guid",
                IEnumeration enumeration => ReservedCSharpNameMapper.Map(enumeration.Name),
                IPrimitiveType primitive => primitive.QueryCSharpTypeName() switch
                {
                    "Guid" => "Guid",
                    "Uri" => "Uri",
                    StringDictionaryTypeName => StringDictionaryTypeName,
                    _ => null
                },
                _ => null
            };
        }

        /// <summary>
        /// Renders serialization statements for one MessagePack DTO property.
        /// </summary>
        /// <param name="property">
        /// The property whose serialization statements are rendered.
        /// </param>
        /// <returns>
        /// The rendered serialization statements.
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="property" /> is <see langword="null" />.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the property has no resolved type or uses a type outside the approved mapping.
        /// </exception>
        private static string RenderMessagePackSerialization(IProperty property)
        {
            ArgumentNullException.ThrowIfNull(property);

            var builder = new StringBuilder();
            var propertyName = property.QueryPropertyName();
            var valueExpression = $"dto.{propertyName}";

            if (!property.QueryIsEnumerable())
            {
                AppendSerializeValue(builder, property, valueExpression, property.QueryIsNullable(), propertyName, 0);

                return builder.ToString();
            }

            AppendLine(builder, 0, $"if ({valueExpression} == null)");
            AppendLine(builder, 0, "{");
            AppendLine(builder, 1, MessagePackWriteNilStatement);
            AppendLine(builder, 0, "}");
            AppendLine(builder, 0, "else");
            AppendLine(builder, 0, "{");
            AppendLine(builder, 1, $"writer.WriteArrayHeader({valueExpression}.Count);");
            AppendLine(builder, 1, string.Empty);
            AppendLine(builder, 1, $"for (var i = 0; i < {valueExpression}.Count; i++)");
            AppendLine(builder, 1, "{");
            AppendSerializeValue(builder, property, $"{valueExpression}[i]", false, $"{propertyName} item", 2);
            AppendLine(builder, 1, "}");
            AppendLine(builder, 0, "}");

            return builder.ToString();
        }

        /// <summary>
        /// Renders deserialization statements for one MessagePack DTO property.
        /// </summary>
        /// <param name="property">
        /// The property whose deserialization statements are rendered.
        /// </param>
        /// <returns>
        /// The rendered deserialization statements.
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="property" /> is <see langword="null" />.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the property has no resolved type or uses a type outside the approved mapping.
        /// </exception>
        private static string RenderMessagePackDeserialization(IProperty property)
        {
            ArgumentNullException.ThrowIfNull(property);

            var builder = new StringBuilder();
            var propertyName = property.QueryPropertyName();
            var destination = $"dto.{propertyName}";
            var localName = $"messagePack{propertyName.TrimStart('@')}Value";

            if (!property.QueryIsEnumerable())
            {
                AppendDeserializeValue(builder, property, new DeserializationContext(destination, false, property.QueryIsNullable(), propertyName, localName, 0));

                return builder.ToString();
            }

            var countName = $"messagePack{propertyName.TrimStart('@')}Count";

            AppendLine(builder, 0, MessagePackTryReadNilCondition);
            AppendLine(builder, 0, "{");
            AppendLine(builder, 1, $"{destination} = null;");
            AppendLine(builder, 0, "}");
            AppendLine(builder, 0, "else");
            AppendLine(builder, 0, "{");
            AppendLine(builder, 1, $"var {countName} = reader.ReadArrayHeader(ref state);");
            AppendLine(builder, 1, $"{destination}.Clear();");
            AppendLine(builder, 1, string.Empty);
            AppendLine(builder, 1, $"if ({destination}.Capacity < {countName})");
            AppendLine(builder, 1, "{");
            AppendLine(builder, 2, $"{destination}.Capacity = {countName};");
            AppendLine(builder, 1, "}");
            AppendLine(builder, 1, string.Empty);
            AppendLine(builder, 1, $"for (var i = 0; i < {countName}; i++)");
            AppendLine(builder, 1, "{");
            AppendDeserializeValue(builder, property, new DeserializationContext(destination, true, false, $"{propertyName} item", localName, 2));
            AppendLine(builder, 1, "}");
            AppendLine(builder, 0, "}");

            return builder.ToString();
        }

        /// <summary>
        /// Appends serialization statements for one scalar value or collection element.
        /// </summary>
        /// <param name="builder">
        /// The target source builder.
        /// </param>
        /// <param name="property">
        /// The modeled property defining the value representation.
        /// </param>
        /// <param name="valueExpression">
        /// The generated expression that supplies the value.
        /// </param>
        /// <param name="nullable">
        /// Whether the value may be encoded as <c>nil</c>.
        /// </param>
        /// <param name="valueDescription">
        /// The value description used in generated validation messages.
        /// </param>
        /// <param name="indentationLevel">
        /// The generated indentation level.
        /// </param>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the property has no resolved type or uses a type outside the approved mapping.
        /// </exception>
        private static void AppendSerializeValue(StringBuilder builder, IProperty property, string valueExpression, bool nullable, string valueDescription, int indentationLevel)
        {
            if (property.Type is IClass || (property.Type is IPrimitiveType && property.Type.QueryCSharpTypeName() == "Guid"))
            {
                if (nullable)
                {
                    AppendLine(builder, indentationLevel, $"if ({valueExpression}.HasValue)");
                    AppendLine(builder, indentationLevel, "{");
                    AppendLine(builder, indentationLevel + 1, $"WriteNested(ref writer, ref state, this.formatterForGuid, {valueExpression}.Value);");
                    AppendLine(builder, indentationLevel, "}");
                    AppendLine(builder, indentationLevel, "else");
                    AppendLine(builder, indentationLevel, "{");
                    AppendLine(builder, indentationLevel + 1, MessagePackWriteNilStatement);
                    AppendLine(builder, indentationLevel, "}");
                }
                else
                {
                    AppendLine(builder, indentationLevel, $"WriteNested(ref writer, ref state, this.formatterForGuid, {valueExpression});");
                }

                return;
            }

            if (property.Type is IEnumeration enumeration)
            {
                AppendSerializeEnumeration(builder, enumeration, valueExpression, nullable, indentationLevel);

                return;
            }

            if (property.Type is not IPrimitiveType)
            {
                throw new InvalidOperationException($"Property '{property.Describe()}' has no supported MessagePack type.");
            }

            switch (property.Type.QueryCSharpTypeName())
            {
                case "bool":
                    AppendSerializeNativeValue(builder, valueExpression, nullable, "WriteBoolean", indentationLevel);
                    break;
                case "int":
                    AppendSerializeNativeValue(builder, valueExpression, nullable, "WriteInt32", indentationLevel);
                    break;
                case "double":
                    AppendSerializeNativeValue(builder, valueExpression, nullable, "WriteDouble", indentationLevel);
                    break;
                case "DateTime":
                    AppendSerializeRoundTripDateTime(builder, valueExpression, nullable, indentationLevel);
                    break;
                case StringDictionaryTypeName:

                    AppendSerializeReferenceValue(builder, valueExpression, !property.QueryIsEnumerable(), valueDescription,
                        "formatterForStringDictionary", "Dictionary", indentationLevel);

                    break;
                case "string":

                    if (nullable)
                    {
                        AppendLine(builder, indentationLevel, $"WriteNested(ref writer, ref state, this.StringFormatter, {valueExpression});");
                    }
                    else
                    {
                        AppendLine(builder, indentationLevel, $"this.WriteRequiredString(ref writer, ref state, {valueExpression}, \"{valueDescription}\");");
                    }

                    break;
                case "Uri":
                    AppendSerializeReferenceValue(builder, valueExpression, nullable, valueDescription, "formatterForUri", "URI", indentationLevel);
                    break;
                default:
                    throw new InvalidOperationException($"Property '{property.Describe()}' uses unsupported MessagePack primitive '{property.Type.Name}'.");
            }
        }

        /// <summary>
        /// Appends deserialization statements for one scalar value or collection element.
        /// </summary>
        /// <param name="builder">
        /// The target source builder.
        /// </param>
        /// <param name="property">
        /// The modeled property defining the value representation.
        /// </param>
        /// <param name="context">
        /// The destination, value validation and generated code context.
        /// </param>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the property has no resolved type or uses a type outside the approved mapping.
        /// </exception>
        private static void AppendDeserializeValue(StringBuilder builder, IProperty property, DeserializationContext context)
        {
            var (destination, addToCollection, nullable, valueDescription, _, indentationLevel) = context;

            if (property.Type is IClass || (property.Type is IPrimitiveType && property.Type.QueryCSharpTypeName() == "Guid"))
            {
                AppendDeserializeNativeValue(builder, destination, addToCollection, nullable,
                    "ReadNested(ref reader, ref state, this.formatterForGuid)", indentationLevel);

                return;
            }

            if (property.Type is IEnumeration enumeration)
            {
                AppendDeserializeEnumeration(builder, enumeration, context);

                return;
            }

            if (property.Type is not IPrimitiveType)
            {
                throw new InvalidOperationException($"Property '{property.Describe()}' has no supported MessagePack type.");
            }

            switch (property.Type.QueryCSharpTypeName())
            {
                case "bool":
                    AppendDeserializeNativeValue(builder, destination, addToCollection, nullable, "reader.ReadBoolean()", indentationLevel);
                    break;
                case "DateTime":
                    AppendDeserializeNativeValue(builder, destination, addToCollection, nullable, $"this.ReadRoundTripDateTime(ref reader, ref state, \"{valueDescription}\")", indentationLevel);
                    break;
                case StringDictionaryTypeName:
                    AppendDeserializeReferenceValue(builder, context, !property.QueryIsEnumerable(), "formatterForStringDictionary", "Dictionary");

                    break;
                case "int":
                    AppendDeserializeNativeValue(builder, destination, addToCollection, nullable, "reader.ReadInt32()", indentationLevel);
                    break;
                case "double":
                    AppendDeserializeNativeValue(builder, destination, addToCollection, nullable, "reader.ReadDouble()", indentationLevel);
                    break;
                case "string":

                    AppendAssignment(builder, destination, addToCollection,
                        nullable ? "ReadNested(ref reader, ref state, this.StringFormatter)" : $"this.ReadRequiredString(ref reader, ref state, \"{valueDescription}\")", indentationLevel);

                    break;
                case "Uri":

                    AppendDeserializeReferenceValue(builder, context, nullable, "formatterForUri", "URI");

                    break;
                default:
                    throw new InvalidOperationException($"Property '{property.Describe()}' uses unsupported MessagePack primitive '{property.Type.Name}'.");
            }
        }

        /// <summary>
        /// Appends reference-value delegation after handling null according to the DTO contract.
        /// </summary>
        /// <param name="builder">The target source builder.</param>
        /// <param name="valueExpression">The generated expression supplying the value.</param>
        /// <param name="nullable">Whether null is permitted.</param>
        /// <param name="valueDescription">The property or collection item description.</param>
        /// <param name="formatterName">The dedicated formatter type.</param>
        /// <param name="typeDescription">The type description used for required-value errors.</param>
        /// <param name="indentationLevel">The generated indentation level.</param>
        private static void AppendSerializeReferenceValue(StringBuilder builder, string valueExpression, bool nullable, string valueDescription,
            string formatterName, string typeDescription, int indentationLevel)
        {
            AppendLine(builder, indentationLevel, $"if ({valueExpression} == null)");
            AppendLine(builder, indentationLevel, "{");

            if (nullable)
            {
                AppendLine(builder, indentationLevel + 1, MessagePackWriteNilStatement);
            }
            else
            {
                AppendLine(builder, indentationLevel + 1, $"throw new MessagePackSerializationException(\"{typeDescription} value '{valueDescription}' may not be null.\");");
            }

            AppendLine(builder, indentationLevel, "}");
            AppendLine(builder, indentationLevel, "else");
            AppendLine(builder, indentationLevel, "{");
            AppendLine(builder, indentationLevel + 1, $"WriteNested(ref writer, ref state, this.{formatterName}, {valueExpression});");
            AppendLine(builder, indentationLevel, "}");
        }

        /// <summary>
        /// Appends reference-value delegation after handling nil according to the DTO contract.
        /// </summary>
        /// <param name="builder">The target source builder.</param>
        /// <param name="context">The destination and value validation context.</param>
        /// <param name="nullable">Whether nil is permitted.</param>
        /// <param name="formatterName">The dedicated formatter type.</param>
        /// <param name="typeDescription">The type description used for required-value errors.</param>
        private static void AppendDeserializeReferenceValue(StringBuilder builder, DeserializationContext context, bool nullable, string formatterName, string typeDescription)
        {
            var (destination, addToCollection, _, valueDescription, _, indentationLevel) = context;

            AppendLine(builder, indentationLevel, MessagePackTryReadNilCondition);
            AppendLine(builder, indentationLevel, "{");

            if (nullable)
            {
                AppendAssignment(builder, destination, addToCollection, "null", indentationLevel + 1);
            }
            else
            {
                AppendLine(builder, indentationLevel + 1, $"throw new MessagePackSerializationException(\"{typeDescription} value '{valueDescription}' may not be nil.\");");
            }

            AppendLine(builder, indentationLevel, "}");
            AppendLine(builder, indentationLevel, "else");
            AppendLine(builder, indentationLevel, "{");
            AppendAssignment(builder, destination, addToCollection, $"ReadNested(ref reader, ref state, this.{formatterName})", indentationLevel + 1);
            AppendLine(builder, indentationLevel, "}");
        }

        /// <summary>
        /// Appends exact lowercase enumeration serialization.
        /// </summary>
        /// <param name="builder">
        /// The target source builder.
        /// </param>
        /// <param name="enumeration">
        /// The modeled enumeration.
        /// </param>
        /// <param name="valueExpression">
        /// The generated expression supplying the enumeration value.
        /// </param>
        /// <param name="nullable">
        /// Whether the value may be encoded as <c>nil</c>.
        /// </param>
        /// <param name="indentationLevel">
        /// The generated indentation level.
        /// </param>
        private static void AppendSerializeEnumeration(StringBuilder builder, IEnumeration enumeration, string valueExpression, bool nullable, int indentationLevel)
        {
            var enumerationName = ReservedCSharpNameMapper.Map(enumeration.Name);
            var formatterName = $"formatterFor{enumerationName.TrimStart('@')}";

            if (nullable)
            {
                AppendLine(builder, indentationLevel, $"if ({valueExpression}.HasValue)");
                AppendLine(builder, indentationLevel, "{");
                AppendLine(builder, indentationLevel + 1, $"WriteNested(ref writer, ref state, this.{formatterName}, {valueExpression}.Value);");
                AppendLine(builder, indentationLevel, "}");
                AppendLine(builder, indentationLevel, "else");
                AppendLine(builder, indentationLevel, "{");
                AppendLine(builder, indentationLevel + 1, MessagePackWriteNilStatement);
                AppendLine(builder, indentationLevel, "}");

                return;
            }

            AppendLine(builder, indentationLevel, $"WriteNested(ref writer, ref state, this.{formatterName}, {valueExpression});");
        }

        /// <summary>
        /// Appends exact lowercase enumeration deserialization.
        /// </summary>
        /// <param name="builder">
        /// The target source builder.
        /// </param>
        /// <param name="enumeration">
        /// The modeled enumeration.
        /// </param>
        /// <param name="context">
        /// The destination, value validation and generated code context.
        /// </param>
        private static void AppendDeserializeEnumeration(StringBuilder builder, IEnumeration enumeration, DeserializationContext context)
        {
            var (destination, addToCollection, nullable, _, _, indentationLevel) = context;
            var enumerationName = ReservedCSharpNameMapper.Map(enumeration.Name);
            var formatterCall = $"ReadNested(ref reader, ref state, this.formatterFor{enumerationName.TrimStart('@')})";

            if (nullable)
            {
                AppendLine(builder, indentationLevel, MessagePackTryReadNilCondition);
                AppendLine(builder, indentationLevel, "{");
                AppendAssignment(builder, destination, addToCollection, "null", indentationLevel + 1);
                AppendLine(builder, indentationLevel, "}");
                AppendLine(builder, indentationLevel, "else");
                AppendLine(builder, indentationLevel, "{");
                AppendAssignment(builder, destination, addToCollection, formatterCall, indentationLevel + 1);
                AppendLine(builder, indentationLevel, "}");

                return;
            }

            AppendAssignment(builder, destination, addToCollection, formatterCall, indentationLevel);
        }

        /// <summary>
        /// Appends invariant round-trip date and time serialization with optional <c>nil</c> handling.
        /// </summary>
        /// <param name="builder">
        /// The target source builder.
        /// </param>
        /// <param name="valueExpression">
        /// The generated expression supplying the date and time.
        /// </param>
        /// <param name="nullable">
        /// Whether the value may be encoded as <c>nil</c>.
        /// </param>
        /// <param name="indentationLevel">
        /// The generated indentation level.
        /// </param>
        private static void AppendSerializeRoundTripDateTime(StringBuilder builder, string valueExpression, bool nullable, int indentationLevel)
        {
            if (!nullable)
            {
                AppendLine(builder, indentationLevel, $"this.WriteRoundTripDateTime(ref writer, ref state, {valueExpression});");

                return;
            }

            AppendLine(builder, indentationLevel, $"if ({valueExpression}.HasValue)");
            AppendLine(builder, indentationLevel, "{");
            AppendLine(builder, indentationLevel + 1, $"this.WriteRoundTripDateTime(ref writer, ref state, {valueExpression}.Value);");
            AppendLine(builder, indentationLevel, "}");
            AppendLine(builder, indentationLevel, "else");
            AppendLine(builder, indentationLevel, "{");
            AppendLine(builder, indentationLevel + 1, MessagePackWriteNilStatement);
            AppendLine(builder, indentationLevel, "}");
        }

        /// <summary>
        /// Appends native scalar serialization with optional <c>nil</c> handling.
        /// </summary>
        /// <param name="builder">
        /// The target source builder.
        /// </param>
        /// <param name="valueExpression">
        /// The generated expression supplying the value.
        /// </param>
        /// <param name="nullable">
        /// Whether the value may be encoded as <c>nil</c>.
        /// </param>
        /// <param name="method">The typed MessagePack buffer write method.</param>
        /// <param name="indentationLevel">
        /// The generated indentation level.
        /// </param>
        private static void AppendSerializeNativeValue(StringBuilder builder, string valueExpression, bool nullable, string method, int indentationLevel)
        {
            if (!nullable)
            {
                AppendLine(builder, indentationLevel, $"writer.{method}({valueExpression});");

                return;
            }

            AppendLine(builder, indentationLevel, $"if ({valueExpression}.HasValue)");
            AppendLine(builder, indentationLevel, "{");
            AppendLine(builder, indentationLevel + 1, $"writer.{method}({valueExpression}.Value);");
            AppendLine(builder, indentationLevel, "}");
            AppendLine(builder, indentationLevel, "else");
            AppendLine(builder, indentationLevel, "{");
            AppendLine(builder, indentationLevel + 1, MessagePackWriteNilStatement);
            AppendLine(builder, indentationLevel, "}");
        }

        /// <summary>
        /// Appends native scalar deserialization with optional <c>nil</c> handling.
        /// </summary>
        /// <param name="builder">
        /// The target source builder.
        /// </param>
        /// <param name="destination">
        /// The generated DTO property receiving the value.
        /// </param>
        /// <param name="addToCollection">
        /// Whether the value is added to a collection instead of assigned.
        /// </param>
        /// <param name="nullable">
        /// Whether the value may be encoded as <c>nil</c>.
        /// </param>
        /// <param name="readExpression">
        /// The MessagePack reader expression that obtains the value.
        /// </param>
        /// <param name="indentationLevel">
        /// The generated indentation level.
        /// </param>
        private static void AppendDeserializeNativeValue(StringBuilder builder, string destination, bool addToCollection, bool nullable,
            string readExpression, int indentationLevel)
        {
            if (!nullable)
            {
                AppendAssignment(builder, destination, addToCollection, readExpression, indentationLevel);

                return;
            }

            AppendLine(builder, indentationLevel, MessagePackTryReadNilCondition);
            AppendLine(builder, indentationLevel, "{");
            AppendAssignment(builder, destination, addToCollection, "null", indentationLevel + 1);
            AppendLine(builder, indentationLevel, "}");
            AppendLine(builder, indentationLevel, "else");
            AppendLine(builder, indentationLevel, "{");
            AppendAssignment(builder, destination, addToCollection, readExpression, indentationLevel + 1);
            AppendLine(builder, indentationLevel, "}");
        }

        /// <summary>
        /// Appends a generated scalar assignment or collection insertion.
        /// </summary>
        /// <param name="builder">
        /// The target source builder.
        /// </param>
        /// <param name="destination">
        /// The generated DTO property receiving the value.
        /// </param>
        /// <param name="addToCollection">
        /// Whether the value is added to a collection instead of assigned.
        /// </param>
        /// <param name="valueExpression">
        /// The expression that supplies the deserialized value.
        /// </param>
        /// <param name="indentationLevel">
        /// The generated indentation level.
        /// </param>
        private static void AppendAssignment(StringBuilder builder, string destination, bool addToCollection, string valueExpression, int indentationLevel)
        {
            AppendLine(builder, indentationLevel, addToCollection ? $"{destination}.Add({valueExpression});" : $"{destination} = {valueExpression};");
        }

        /// <summary>
        /// Appends one deterministically indented generated source line.
        /// </summary>
        /// <param name="builder">
        /// The target source builder.
        /// </param>
        /// <param name="indentationLevel">
        /// The generated indentation level.
        /// </param>
        /// <param name="line">
        /// The line content without leading indentation.
        /// </param>
        private static void AppendLine(StringBuilder builder, int indentationLevel, string line)
        {
            builder.Append(' ', indentationLevel * 4);
            builder.AppendLine(line);
        }

        /// <summary>
        /// Queries the accessor declaration shared by generated DTO and POCO properties.
        /// </summary>
        /// <param name="property">
        /// The UML property.
        /// </param>
        /// <returns>
        /// A getter-only declaration for a derived or derived-union property; otherwise,
        /// a get-and-set declaration.
        /// </returns>
        private static string QueryAccessors(IProperty property) => QueryIsDerived(property) ? "{ get; }" : "{ get; set; }";

        /// <summary>
        /// Determines whether the UML property represents derived state.
        /// </summary>
        /// <param name="property">
        /// The UML property.
        /// </param>
        /// <returns>
        /// <see langword="true" /> for a derived or derived-union property.
        /// </returns>
        private static bool QueryIsDerived(IProperty property) => property.IsDerived || property.IsDerivedUnion;

        /// <summary>
        /// Queries the implementation suffix for a concrete POCO property.
        /// </summary>
        /// <param name="property">
        /// The UML property.
        /// </param>
        /// <param name="propertyName">
        /// The generated C# property name.
        /// </param>
        /// <param name="propertyTypeName">
        /// The generated C# property type.
        /// </param>
        /// <returns>
        /// Computation delegation for derived state; otherwise, mutable accessors
        /// and any required collection initializer.
        /// </returns>
        private static string QueryPocoImplementationSuffix(IProperty property, string propertyName, string propertyTypeName)
        {
            if (QueryIsDerived(property))
            {
                return $"=> this.Compute{propertyName}();";
            }

            return $"{QueryAccessors(property)}" + QueryCollectionInitializer(property, propertyTypeName);
        }

        /// <summary>
        /// Queries the initializer for a generated concrete collection property.
        /// </summary>
        /// <param name="property">
        /// The UML property.
        /// </param>
        /// <param name="propertyTypeName">
        /// The mapped artifact-specific C# property type.
        /// </param>
        /// <returns>
        /// An empty collection initializer when required; otherwise, an empty string.
        /// </returns>
        private static string QueryCollectionInitializer(IProperty property, string propertyTypeName)
        {
            return property.QueryIsEnumerable() || propertyTypeName.StartsWith("Dictionary<", StringComparison.Ordinal) ? " = [];" : string.Empty;
        }

        /// <summary>
        /// Queries the scalar opposite whose column stores a collection that has no link table.
        /// </summary>
        /// <param name="property">
        /// The collection stored through its scalar opposite.
        /// </param>
        /// <returns>
        /// The eligible scalar opposite, which is always owned by a class.
        /// </returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the property has no eligible scalar opposite.
        /// </exception>
        private static IProperty QuerySqlOpposite(IProperty property)
        {
            return property.QuerySqlScalarOpposite()
                   ?? throw new InvalidOperationException($"Property '{property.Name}' has no eligible scalar opposite column that stores it.");
        }

        /// <summary>
        /// Groups the generated deserialization destination and value context.
        /// </summary>
        /// <param name="Destination">
        /// The generated expression identifying the assignment destination or target collection.
        /// </param>
        /// <param name="AddToCollection">
        /// Whether to add the decoded value to a collection instead of assigning it.
        /// </param>
        /// <param name="Nullable">
        /// Whether the decoded value may be <see langword="null" />.
        /// </param>
        /// <param name="ValueDescription">
        /// The modeled value description used in validation messages.
        /// </param>
        /// <param name="LocalName">
        /// The identifier used for a generated local variable.
        /// </param>
        /// <param name="IndentationLevel">
        /// The indentation level of the generated statements.
        /// </param>
        private readonly record struct DeserializationContext(string Destination, bool AddToCollection, bool Nullable, string ValueDescription,
            string LocalName, int IndentationLevel);
    }
}
