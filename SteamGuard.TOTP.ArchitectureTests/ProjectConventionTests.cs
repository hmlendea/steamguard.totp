using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

using NUnit.Framework;

namespace SteamGuard.TOTP.ArchitectureTests
{
    [TestFixture]
    public sealed class ProjectConventionTests
    {
        private const string ProductionProjectPath = "SteamGuard.TOTP/SteamGuard.TOTP.csproj";
        private const string UnitTestProjectPath = "SteamGuard.TOTP.UnitTests/SteamGuard.TOTP.UnitTests.csproj";
        private const string ArchitectureTestProjectPath = "SteamGuard.TOTP.ArchitectureTests/SteamGuard.TOTP.ArchitectureTests.csproj";
        private const string IntegrationTestProjectPath = "SteamGuard.TOTP.IntegrationTests/SteamGuard.TOTP.IntegrationTests.csproj";
        private const string SolutionPath = "SteamGuard.TOTP.slnx";

        [TestCase(ProductionProjectPath, "true")]
        [TestCase(UnitTestProjectPath, "false")]
        [TestCase(ArchitectureTestProjectPath, "false")]
        [TestCase(IntegrationTestProjectPath, "false")]
        public void GivenProjects_WhenRead_ThenRequiredPropertiesAreDeclared(string projectPath, string isPackable)
        {
            XDocument project = ReadProject(projectPath);

            AssertProjectProperty(project, projectPath, "TargetFramework", "net10.0");
            AssertProjectProperty(project, projectPath, "ImplicitUsings", "disable");
            AssertProjectProperty(project, projectPath, "LangVersion", "latest");
            AssertProjectProperty(project, projectPath, "Nullable", "enable");
            AssertProjectProperty(project, projectPath, "IsPackable", isPackable);
        }

        [TestCase(UnitTestProjectPath)]
        [TestCase(ArchitectureTestProjectPath)]
        [TestCase(IntegrationTestProjectPath)]
        public void GivenTestProjects_WhenRead_ThenTestFlagsAreDeclared(string projectPath)
        {
            XDocument project = ReadProject(projectPath);

            AssertProjectProperty(project, projectPath, "IsTestProject", "true");
            AssertProjectProperty(project, projectPath, "ExcludeFromCodeCoverage", "true");
        }

        [TestCase(ProductionProjectPath)]
        [TestCase(UnitTestProjectPath)]
        [TestCase(ArchitectureTestProjectPath)]
        public void GivenProjects_WhenRead_ThenPackageReferencesAreAlphabetised(string projectPath)
        {
            string[] packages = ReadProject(projectPath).Descendants("PackageReference")
                .Select(reference => reference.Attribute("Include")?.Value ?? string.Empty)
                .ToArray();

            Assert.That(packages, Is.Not.Empty, $"{projectPath}: package references are required.");
            Assert.That(packages, Is.EqualTo(packages.OrderBy(package => package, StringComparer.Ordinal).ToArray()), $"{projectPath}: package references must be alphabetised.");
        }

        [Test]
        public void GivenSolutionFile_WhenRead_ThenItUsesTheSdkStyleShape()
        {
            string solutionText = EmbeddedSources.ReadProjectFile(SolutionPath);
            XDocument solution = XDocument.Parse(solutionText);

            Assert.That(solution.Root?.Name.LocalName, Is.EqualTo("Solution"), "The solution must start with the Solution element.");
            Assert.That(solution.Root?.Attributes(), Is.Empty, "The Solution element must not declare attributes.");
            Assert.That(solutionText.TrimStart().StartsWith("<?xml", StringComparison.Ordinal), Is.False, "The solution must not declare an XML declaration.");
            Assert.That(solution.Descendants("Version"), Is.Empty, "The solution must not declare a Version element.");
        }

        [Test]
        public void GivenSolutionFile_WhenRead_ThenProjectsAreOrderedAndShapedCorrectly()
        {
            XDocument solution = XDocument.Parse(EmbeddedSources.ReadProjectFile(SolutionPath));
            XElement[] projects = solution.Descendants("Project").ToArray();
            string[] paths = projects
                .Select(project => project.Attribute("Path")?.Value ?? string.Empty)
                .ToArray();

            Assert.That(projects.All(project => project.Attributes().Count() == 1), Is.True, "Project elements may declare only the Path attribute.");
            Assert.That(
                paths,
                Is.EqualTo(new[]
                {
                    "SteamGuard.TOTP/SteamGuard.TOTP.csproj",
                    "SteamGuard.TOTP.ArchitectureTests/SteamGuard.TOTP.ArchitectureTests.csproj",
                    "SteamGuard.TOTP.IntegrationTests/SteamGuard.TOTP.IntegrationTests.csproj",
                    "SteamGuard.TOTP.UnitTests/SteamGuard.TOTP.UnitTests.csproj"
                }),
                "Projects must be ordered as main project, source projects, then test projects.");
            Assert.That(paths.Any(path => path.Contains("/src/", StringComparison.Ordinal)), Is.False, "Projects must not nest under a src folder.");

            foreach (string path in paths)
            {
                string folder = path.Substring(0, path.LastIndexOf('/'));
                string projectName = path.Substring(folder.Length + 1, path.Length - folder.Length - ".csproj".Length - 1);

                Assert.That(folder, Is.EqualTo(projectName), $"{path}: project folders must be named after their projects.");
            }
        }

        [Test]
        public void GivenTestProjects_WhenRead_ThenNamesFollowTheProjectConvention()
        {
            const string mainProjectName = "SteamGuard.TOTP";

            Assert.That(
                Path.GetFileNameWithoutExtension(UnitTestProjectPath),
                Is.EqualTo($"{mainProjectName}.UnitTests"),
                "The unit test project must be named after the main project.");
            Assert.That(
                Path.GetFileNameWithoutExtension(ArchitectureTestProjectPath),
                Is.EqualTo($"{mainProjectName}.ArchitectureTests"),
                "The architecture test project must be named after the root namespace.");
        }

        private static XDocument ReadProject(string projectPath)
            => XDocument.Parse(EmbeddedSources.ReadProjectFile(projectPath));

        private static void AssertProjectProperty(XDocument project, string projectPath, string propertyName, string expectedValue)
            => Assert.That(
                project.Descendants(propertyName).FirstOrDefault()?.Value,
                Is.EqualTo(expectedValue),
                $"{projectPath}: {propertyName} must be {expectedValue}.");
    }
}