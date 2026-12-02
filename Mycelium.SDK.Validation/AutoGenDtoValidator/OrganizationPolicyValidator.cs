// ------------------------------------------------------------------------------------------------
//  <copyright file="OrganizationPolicyValidator.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

// ------------------------------------------------------------------------------------------------
// --------THIS IS AN AUTOMATICALLY GENERATED FILE. ANY MANUAL CHANGES WILL BE OVERWRITTEN!--------
// ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.Validation
{
    using System;
    using System.CodeDom.Compiler;

    using FluentValidation;

    /// <summary>
    /// Validates local data for objects implementing <see cref="Mycelium.SDK.DTO.IOrganizationPolicy" />.
    /// </summary>
    [GeneratedCode("Mycelium.SDK", "latest")]
    public partial class OrganizationPolicyValidator : AuditableThingValidator<Mycelium.SDK.DTO.IOrganizationPolicy>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="OrganizationPolicyValidator" /> class
        /// and registers its generated and handwritten data-validation rules.
        /// </summary>
        public OrganizationPolicyValidator()
        {
            this.RuleFor(dto => dto.OwningOrganization).NotEmpty();
        }
    }
}

// ------------------------------------------------------------------------------------------------
// --------THIS IS AN AUTOMATICALLY GENERATED FILE. ANY MANUAL CHANGES WILL BE OVERWRITTEN!--------
// ------------------------------------------------------------------------------------------------
