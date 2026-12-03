// ------------------------------------------------------------------------------------------------
//  <copyright file="FunctionalDataServiceIcdTestFixture.cs" company="Starion Group S.A.">
//
//    Copyright 2026 Starion Group S.A.
//    SPDX-License-Identifier: Apache-2.0
//
//  </copyright>
//  ------------------------------------------------------------------------------------------------

namespace Mycelium.SDK.CodeGenerator.Tests.OpenApi
{
    using Mycelium.SDK.CodeGenerator.Extensions;
    using Mycelium.SDK.CodeGenerator.Tests.Generators.UmlHandleBarsGenerators;

    using uml4net.Extensions;
    using uml4net.StructuredClassifiers;

    /// <summary>
    /// Pins that the Functional Data Service ICD and the Fabric model the data transfer objects are generated
    /// from name the same classes, so that every data transfer object the generated client sends or reads
    /// exists in the SDK.
    /// </summary>
    /// <remarks>
    /// The two arrive in separate packages. Only the class names are compared: ICD 0.4.1 is aligned with a
    /// later Fabric model than the one the SDK is generated from, and their properties differ until the
    /// model package is bumped.
    /// </remarks>
    [TestFixture]
    public class FunctionalDataServiceIcdTestFixture
    {
        [Test]
        public async Task VerifyThatEveryDataTransferObjectOfTheIcdIsAConcreteClassOfTheFabricModel()
        {
            var document = await OpenApiLoadingTestFixture.ReadFunctionalDataServiceApiAsync();

            var icdClassNames = document.Components.Schemas.Values
                .Single(schema => schema.QueryIsDiscriminatedUnion())
                .OneOf
                .Select(schema => schema.QueryClassName())
                .OrderBy(className => className, StringComparer.Ordinal)
                .ToArray();

            var modelClassNames = GeneratorSetupFixture.QueryFunctionalDataPackage(GeneratorSetupFixture.ReadFunctionalData())
                .QueryPackages()
                .SelectMany(package => package.PackagedElement.OfType<IClass>())
                .Where(umlClass => !umlClass.IsAbstract)
                .Select(umlClass => umlClass.Name)
                .OrderBy(className => className, StringComparer.Ordinal)
                .ToArray();

            Assert.That(icdClassNames, Is.EqualTo(modelClassNames), "The ICD and the Fabric model do not name the same concrete classes.");
        }
    }
}
