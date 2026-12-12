using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Xml.Linq;

using NUnit.Framework;

namespace SteamGuard.TOTP.ArchitectureTests
{
    [TestFixture]
    public sealed class ProductionIsolationTests
    {
        private const string ProductionProjectPath = "SteamGuard.TOTP/SteamGuard.TOTP.csproj";

        [Test]
        public void GivenProductionAssembly_WhenInspectingReferences_ThenTestAssembliesAreExcluded()
        {
            AssemblyName[] references = ProductionArchitecture.Assembly.GetReferencedAssemblies();

            Assert.That(references, Is.Not.Empty, "The production assembly must declare its references.");
            Assert.That(
                references.Where(reference => IsTestingDependency(reference.Name ?? string.Empty)),
                Is.Empty,
                "The production assembly must not reference test projects or testing frameworks.");
        }

        [Test]
        public void GivenProductionAssembly_WhenInspectingVisibility_ThenInternalsAreNotExposed()
            => Assert.That(
                ProductionArchitecture.Assembly.GetCustomAttributes<InternalsVisibleToAttribute>(),
                Is.Empty,
                "Production internals must not be exposed through InternalsVisibleTo.");

        [Test]
        public void GivenProductionProject_WhenInspectingDependencies_ThenTestDependenciesAreExcluded()
        {
            XDocument project = XDocument.Parse(EmbeddedSources.ReadProjectFile(ProductionProjectPath));
            XElement[] references = project.Descendants()
                .Where(element => element.Name.LocalName is "ProjectReference" or "PackageReference" or "Reference")
                .ToArray();

            Assert.That(references, Is.Not.Empty, "The production project must declare its dependencies.");
            Assert.That(
                references.Where(reference => IsTestingDependency(reference.Attribute("Include")?.Value ?? string.Empty)),
                Is.Empty,
                "The production project must not declare test project or framework dependencies.");
            Assert.That(
                project.Descendants().Where(IsInternalsVisibilityDeclaration),
                Is.Empty,
                "The production project must not declare InternalsVisibleTo.");
        }

        private static bool IsTestingDependency(string dependencyName)
            => dependencyName.Contains("Tests", StringComparison.OrdinalIgnoreCase) ||
                dependencyName.StartsWith("NUnit", StringComparison.OrdinalIgnoreCase) ||
                dependencyName.StartsWith("xunit", StringComparison.OrdinalIgnoreCase) ||
                dependencyName.StartsWith("Moq", StringComparison.OrdinalIgnoreCase) ||
                dependencyName.StartsWith("TngTech.ArchUnitNET", StringComparison.OrdinalIgnoreCase) ||
                dependencyName.StartsWith("ArchUnitNET", StringComparison.OrdinalIgnoreCase) ||
                dependencyName.StartsWith("Microsoft.NET.Test.Sdk", StringComparison.OrdinalIgnoreCase) ||
                dependencyName.StartsWith("Microsoft.TestPlatform", StringComparison.OrdinalIgnoreCase);

        private static bool IsInternalsVisibilityDeclaration(XElement element)
            => string.Equals(element.Name.LocalName, "InternalsVisibleTo", StringComparison.Ordinal) ||
                string.Equals(
                    element.Attribute("Include")?.Value,
                    typeof(InternalsVisibleToAttribute).FullName,
                    StringComparison.Ordinal);
    }
}