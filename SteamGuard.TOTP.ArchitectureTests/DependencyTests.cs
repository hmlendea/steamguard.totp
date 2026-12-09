using System;
using System.Linq;
using System.Reflection;

using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.NUnit;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace SteamGuard.TOTP.ArchitectureTests
{
    [TestFixture]
    public sealed class DependencyTests
    {
        private const string SteamGuardType = "SteamGuard.TOTP.SteamGuard";
        private const string SteamGuardContract = "SteamGuard.TOTP.ISteamGuard";
        private const string TimeStepProviderType = "SteamGuard.TOTP.TimeStepProvider";
        private const string TimeStepProviderContract = "SteamGuard.TOTP.ITimeStepProvider";

        [TestCase("Microsoft.AspNetCore")]
        [TestCase("Microsoft.EntityFrameworkCore")]
        [TestCase("Microsoft.Extensions.DependencyInjection")]
        [TestCase("AWSSDK.DynamoDBv2")]
        [TestCase("Dapper")]
        [TestCase("MediatR")]
        [TestCase("NUnit")]
        [TestCase("Moq")]
        [TestCase("TngTech.ArchUnitNET")]
        [TestCase("ArchUnitNET")]
        [TestCase("xunit")]
        [TestCase("Microsoft.CodeAnalysis")]
        public void GivenProductionAssembly_WhenInspectingReferences_ThenForbiddenFrameworksAreAbsent(string forbiddenPrefix)
        {
            AssemblyName[] references = ProductionArchitecture.Assembly.GetReferencedAssemblies();

            Assert.That(references, Is.Not.Empty, "The production assembly must declare its references.");
            Assert.That(
                references.Where(reference => (reference.Name ?? string.Empty).StartsWith(forbiddenPrefix, StringComparison.OrdinalIgnoreCase)),
                Is.Empty,
                $"The production assembly must not reference {forbiddenPrefix}.");
        }

        [Test]
        public void GivenSteamGuard_WhenInspectingDependencies_ThenItUsesTheTimeAbstraction()
        {
            IObjectProvider<IType> steamGuard = Types().That().HaveFullName(SteamGuardType);
            IObjectProvider<IType> timeStepContract = Types().That().HaveFullName(TimeStepProviderContract);

            Assert.That(steamGuard.GetObjects(ProductionArchitecture.Model), Is.Not.Empty, "The SteamGuard selector must match production types.");
            Assert.That(timeStepContract.GetObjects(ProductionArchitecture.Model), Is.Not.Empty, "The ITimeStepProvider selector must match production types.");

            Types().That().Are(steamGuard).Should().DependOnAny(timeStepContract)
                .Because("SteamGuard must obtain the current time step through ITimeStepProvider")
                .Check(ProductionArchitecture.Model);
        }

        [Test]
        public void GivenProductionTypes_WhenInspectingDependencies_ThenTheDocumentedDirectionIsAcyclic()
        {
            IObjectProvider<IType> steamGuard = Types().That().HaveFullName(SteamGuardType);
            IObjectProvider<IType> steamGuardContract = Types().That().HaveFullName(SteamGuardContract);
            IObjectProvider<IType> timeStepProvider = Types().That().HaveFullName(TimeStepProviderType);
            IObjectProvider<IType> timeStepContract = Types().That().HaveFullName(TimeStepProviderContract);

            Assert.That(steamGuard.GetObjects(ProductionArchitecture.Model), Is.Not.Empty, "The SteamGuard selector must match production types.");
            Assert.That(steamGuardContract.GetObjects(ProductionArchitecture.Model), Is.Not.Empty, "The ISteamGuard selector must match production types.");
            Assert.That(timeStepProvider.GetObjects(ProductionArchitecture.Model), Is.Not.Empty, "The TimeStepProvider selector must match production types.");
            Assert.That(timeStepContract.GetObjects(ProductionArchitecture.Model), Is.Not.Empty, "The ITimeStepProvider selector must match production types.");

            Types().That().Are(timeStepProvider).Should().NotDependOnAny(steamGuard)
                .Because("TimeStepProvider must not depend on the Steam Guard implementation")
                .Check(ProductionArchitecture.Model);
            Types().That().Are(steamGuardContract).Should().NotDependOnAny(steamGuard)
                .Because("ISteamGuard must not depend on its implementation")
                .Check(ProductionArchitecture.Model);
            Types().That().Are(timeStepContract).Should().NotDependOnAny(timeStepProvider)
                .Because("ITimeStepProvider must not depend on its implementation")
                .Check(ProductionArchitecture.Model);
        }

        [Test]
        public void GivenSteamGuardSource_WhenInspectingTheConcreteTimeProvider_ThenOnlyConstructorsComposeIt()
        {
            const string source = "SteamGuard.cs";
            SyntaxNode root = EmbeddedSources.ParseProduction(source).GetRoot();

            Assert.That(root.DescendantNodes().OfType<FieldDeclarationSyntax>().Any(field => field.Declaration.Type.ToString() == "TimeStepProvider"), Is.False, $"{source}: fields must use the time abstraction.");
            Assert.That(root.DescendantNodes().OfType<PropertyDeclarationSyntax>().Any(property => property.Type.ToString() == "TimeStepProvider"), Is.False, $"{source}: properties must use the time abstraction.");
            Assert.That(root.DescendantNodes().OfType<MethodDeclarationSyntax>().Any(method => method.ReturnType.ToString() == "TimeStepProvider"), Is.False, $"{source}: methods must use the time abstraction.");
            Assert.That(root.DescendantNodes().OfType<ParameterSyntax>().Any(parameter => parameter.Type?.ToString() == "TimeStepProvider"), Is.False, $"{source}: parameters must use the time abstraction.");

            ObjectCreationExpressionSyntax[] compositions = root.DescendantNodes()
                .OfType<ObjectCreationExpressionSyntax>()
                .Where(creation => creation.Type.ToString() == "TimeStepProvider")
                .ToArray();

            foreach (ObjectCreationExpressionSyntax composition in compositions)
            {
                Assert.That(
                    composition.Ancestors().OfType<ConstructorDeclarationSyntax>().Any(),
                    Is.True,
                    $"{source}: TimeStepProvider may only be composed by a constructor.");
            }
        }
    }
}