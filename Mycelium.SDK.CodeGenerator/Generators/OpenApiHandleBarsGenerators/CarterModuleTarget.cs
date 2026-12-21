// ------------------------------------------------------------------------------------------------
//  <copyright file="CarterModuleTarget.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.CodeGenerator.Generators.OpenApiHandleBarsGenerators
{
    /// <summary>
    /// Identifies the Fabric server whose Carter modules are generated, and so the template rendered.
    /// </summary>
    /// <remarks>
    /// The targets share the route registration, and their templates carry the namespace and documentation
    /// of the module. The FunctionalDataServer also has the handlers of its modules and an operations
    /// interface per tag generated.
    /// </remarks>
    public enum CarterModuleTarget
    {
        /// <summary>
        /// The ConcurrentServer, which exposes the OMG Systems Modeling API and Services.
        /// </summary>
        ConcurrentServer,

        /// <summary>
        /// The FunctionalDataServer, which exposes the Mycelium Functional Data Service interface control
        /// document.
        /// </summary>
        FunctionalDataServer
    }
}
