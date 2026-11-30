// ------------------------------------------------------------------------------------------------
//  <copyright file="RepresentativeElementClasses.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.CodeGenerator.Tests.Expected
{
    using System.Collections;

    /// <summary>
    /// Supplies the SysML v2 and KerML metaclass names selected for representative generated-source golden comparisons.
    /// The selection mirrors the INTERESTING CLASSIFIERS sections of the uml4net model inspector report of SysML_only_xmi.uml (packages SysML and KerML).
    /// </summary>
    public sealed class RepresentativeElementClasses : IEnumerable<string>
    {
        /// <summary>
        /// The selected metaclass names in test-case enumeration order.
        /// </summary>
        private static readonly string[] Names =
        [
            "AcceptActionUsage",
            "AnnotatingElement",
            "Annotation",
            "Association",
            "AttributeUsage",
            "BooleanExpression",
            "CalculationUsage",
            "CaseUsage",
            "ConjugatedPortDefinition",
            "ConjugatedPortTyping",
            "ConnectionUsage",
            "Connector",
            "Dependency",
            "Element",
            "EnumerationDefinition",
            "Feature",
            "FeatureTyping",
            "FeatureValue",
            "Flow",
            "FramedConcernMembership",
            "InterfaceUsage",
            "LiteralInteger",
            "LiteralRational",
            "Membership",
            "MultiplicityRange",
            "Namespace",
            "OccurrenceUsage",
            "OwningMembership",
            "ReferenceSubsetting",
            "Relationship",
            "RequirementUsage",
            "SelectExpression",
            "Subclassification",
            "TextualRepresentation",
            "TriggerInvocationExpression",
            "Usage",
            "VariantMembership",
            "VerificationCaseDefinition",
            "ViewpointDefinition"
        ];

        /// <summary>
        /// Returns an enumerator over the selected metaclass names.
        /// </summary>
        /// <returns>
        /// An enumerator over the metaclass names used for representative golden comparisons.
        /// </returns>
        public IEnumerator<string> GetEnumerator() => ((IEnumerable<string>)Names).GetEnumerator();

        /// <summary>
        /// Returns an enumerator over the selected metaclass names.
        /// </summary>
        /// <returns>
        /// An enumerator over the metaclass names used for representative golden comparisons.
        /// </returns>
        IEnumerator IEnumerable.GetEnumerator() => this.GetEnumerator();
    }
}
