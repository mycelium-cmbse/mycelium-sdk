// ------------------------------------------------------------------------------------------------
//  <copyright file="OpenApiParameterHelper.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.CodeGenerator.HandleBarHelpers
{
    using System.Security;

    using HandlebarsDotNet;

    using Microsoft.OpenApi;

    using Mycelium.SDK.CodeGenerator.Extensions;

    /// <summary>
    /// Provides Handlebars support for the OpenAPI parameters of a client method or of a Carter handler.
    /// </summary>
    public static class OpenApiParameterHelper
    {
        /// <summary>
        /// Registers the parameter helpers.
        /// </summary>
        /// <param name="handlebars">
        /// The Handlebars environment in which the parameter helpers are registered.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="handlebars"/> is <see langword="null" />.
        /// </exception>
        public static void RegisterOpenApiParameterHelper(this IHandlebars handlebars)
        {
            ArgumentNullException.ThrowIfNull(handlebars);

            handlebars.RegisterHelper("Parameter.WriteName", (writer, _, arguments) =>
            {
                var parameter = arguments.QuerySingle<IOpenApiParameter>("{{Parameter.WriteName}}");

                writer.WriteSafeString(parameter.QueryIdentifier());
            });

            handlebars.RegisterHelper("Parameter.WriteKey", (writer, _, arguments) =>
            {
                var parameter = arguments.QuerySingle<IOpenApiParameter>("{{Parameter.WriteKey}}");

                writer.WriteSafeString(parameter.Name);
            });

            handlebars.RegisterHelper("Parameter.WriteTypeName", (writer, _, arguments) =>
            {
                var parameter = arguments.QuerySingle<IOpenApiParameter>("{{Parameter.WriteTypeName}}");

                writer.WriteSafeString(parameter.QueryCSharpTypeName());
            });

            handlebars.RegisterHelper("Parameter.WriteDefaultValue", (writer, _, arguments) =>
            {
                var parameter = arguments.QuerySingle<IOpenApiParameter>("{{Parameter.WriteDefaultValue}}");

                writer.WriteSafeString(parameter.QueryCSharpDefaultValue());
            });

            handlebars.RegisterHelper("Parameter.WriteXmlDocumentation", (writer, _, arguments) =>
            {
                var parameter = arguments.QuerySingle<IOpenApiParameter>("{{Parameter.WriteXmlDocumentation}}");

                writer.WriteSafeString(SecurityElement.Escape(parameter.QueryDocumentation()));
            });
        }
    }
}
