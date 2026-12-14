using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace SteamGuard.TOTP.ArchitectureTests
{
    [TestFixture]
    public sealed class TestingAndRemainingConventionTests
    {
        private static readonly Regex TestNamePattern = new(
            @"^Given.+_When.+_Then.+",
            RegexOptions.None,
            Regex.InfiniteMatchTimeout);
        private static readonly Regex ForbiddenProductionCallPattern = new(
            @"\bDateTime\.(Now|Today)\b|\.Result\s*[,)]|\.Wait\(\)|Console\.(Write|Read)|\bDebug\.(Write|Assert)",
            RegexOptions.None,
            Regex.InfiniteMatchTimeout);

        [Test]
        public void GivenUnitTestSources_WhenChecked_ThenTestNamesFollowGivenWhenThen()
        {
            foreach (string source in EmbeddedSources.UnitTestSources)
            {
                SyntaxNode root = EmbeddedSources.ParseUnitTest(source).GetRoot();

                foreach (MethodDeclarationSyntax method in root.DescendantNodes().OfType<MethodDeclarationSyntax>()
                    .Where(IsTestMethod))
                {
                    Assert.That(
                        TestNamePattern.IsMatch(method.Identifier.ValueText),
                        Is.True,
                        $"{source}: test '{method.Identifier.ValueText}' must be named Given..._When..._Then....");
                }
            }
        }

        [Test]
        public void GivenUnitTestSources_WhenChecked_ThenFixturesUseTestFixtureAndSetUp()
        {
            foreach (string source in EmbeddedSources.UnitTestSources)
            {
                SyntaxNode root = EmbeddedSources.ParseUnitTest(source).GetRoot();

                foreach (ClassDeclarationSyntax declaration in root.DescendantNodes().OfType<ClassDeclarationSyntax>()
                    .Where(candidate => candidate.Members.OfType<MethodDeclarationSyntax>().Any(IsTestMethod)))
                {
                    bool hasFixtureAttribute = declaration.AttributeLists.SelectMany(list => list.Attributes)
                        .Any(attribute => attribute.Name.ToString().Contains("TestFixture", StringComparison.Ordinal));

                    Assert.That(
                        hasFixtureAttribute || declaration.Members.OfType<MethodDeclarationSyntax>().Any(method =>
                            method.AttributeLists.SelectMany(list => list.Attributes).Any(attribute => attribute.Name.ToString().Contains("SetUp", StringComparison.Ordinal))),
                        Is.True,
                        $"{source}: fixture '{declaration.Identifier.ValueText}' must declare [TestFixture] or a [SetUp] SetUp() method.");
                }
            }
        }

        [Test]
        public void GivenUnitTestSources_WhenChecked_ThenHelpersArePrivateStaticAtBottom()
        {
            foreach (string source in EmbeddedSources.UnitTestSources)
            {
                SyntaxNode root = EmbeddedSources.ParseUnitTest(source).GetRoot();

                foreach (ClassDeclarationSyntax declaration in root.DescendantNodes().OfType<ClassDeclarationSyntax>())
                {
                    MemberDeclarationSyntax[] members = declaration.Members.ToArray();
                    int lastTestIndex = -1;
                    for (int index = 0; index < members.Length; index++)
                    {
                        if (members[index] is MethodDeclarationSyntax method && IsTestMethod(method))
                        {
                            lastTestIndex = index;
                        }
                    }

                    for (int index = 0; index < lastTestIndex; index++)
                    {
                        if (members[index] is MethodDeclarationSyntax helper &&
                            !IsTestMethod(helper) &&
                            helper.Modifiers.Any(modifier => modifier.ValueText == "private") &&
                            helper.Modifiers.Any(modifier => modifier.ValueText == "static") &&
                            helper.Identifier.ValueText.StartsWith("Create", StringComparison.Ordinal))
                        {
                            Assert.Fail($"{source}: helper '{helper.Identifier.ValueText}' must be placed below the tests.");
                        }
                    }
                }
            }
        }

        [Test]
        public void GivenUnitTestSources_WhenChecked_ThenParameterisedTestsHaveAtLeastTwoCases()
        {
            foreach (string source in EmbeddedSources.UnitTestSources)
            {
                SyntaxNode root = EmbeddedSources.ParseUnitTest(source).GetRoot();

                foreach (MethodDeclarationSyntax method in root.DescendantNodes().OfType<MethodDeclarationSyntax>()
                    .Where(candidate => IsTestMethod(candidate) && candidate.ParameterList.Parameters.Count > 0))
                {
                    int caseCount = method.AttributeLists.SelectMany(list => list.Attributes)
                        .Count(attribute => attribute.Name.ToString().Contains("TestCase", StringComparison.Ordinal));

                    Assert.That(
                        caseCount, Is.GreaterThanOrEqualTo(2),
                        $"{source}: parameterised test '{method.Identifier.ValueText}' requires at least two cases.");
                }
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoCultureOrBlockingRisksExist()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                Match match = ForbiddenProductionCallPattern.Match(EmbeddedSources.ReadProduction(source));
                Assert.That(match.Success, Is.False, $"{source}: forbidden call '{match.Value}' (DateTime.Now/Today, .Result, .Wait(), Console, Debug).");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenPrimaryConstructorParametersAreUsedDirectly()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                SyntaxNode root = EmbeddedSources.ParseProduction(source).GetRoot();

                foreach (ClassDeclarationSyntax declaration in root.DescendantNodes().OfType<ClassDeclarationSyntax>()
                    .Where(candidate => candidate.ParameterList != null))
                {
                    string[] parameterNames = declaration.ParameterList.Parameters
                        .Select(parameter => parameter.Identifier.ValueText)
                        .ToArray();

                    IEnumerable<string> fieldNames = declaration.Members.OfType<FieldDeclarationSyntax>()
                        .SelectMany(field => field.Declaration.Variables)
                        .Select(variable => variable.Identifier.ValueText);

                    Assert.That(
                        fieldNames.Any(name => parameterNames.Contains(name)),
                        Is.False,
                        $"{source}: '{declaration.Identifier.ValueText}' primary constructor parameters must be used directly, not duplicated as fields.");
                }
            }
        }

        [Test]
        public void GivenProductionInterfaces_WhenChecked_ThenInterfaceMembersArePublicMethodsOnly()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                SyntaxNode root = EmbeddedSources.ParseProduction(source).GetRoot();

                foreach (InterfaceDeclarationSyntax declaration in root.DescendantNodes().OfType<InterfaceDeclarationSyntax>())
                {
                    foreach (MemberDeclarationSyntax member in declaration.Members)
                    {
                        Assert.That(
                            member is MethodDeclarationSyntax,
                            Is.True,
                            $"{source}: interface member '{member}' in this library must be a method.");
                    }
                }
            }
        }

        [Test]
        public void GivenProductionAssembly_WhenInspectingTypes_ThenInterfacesArePublicAndSealedClassesSealed()
        {
            foreach (Type type in ProductionArchitecture.Assembly.GetTypes())
            {
                if (type.IsInterface)
                {
                    Assert.That(type.IsPublic, Is.True, $"{type.FullName}: interfaces must be public.");
                }

                if (type.IsClass && !type.IsAbstract)
                {
                    Assert.That(type.IsSealed, Is.True, $"{type.FullName}: concrete classes must be sealed.");
                }
            }
        }

        [Test]
        public void GivenProductionAssembly_WhenInspectingReferences_ThenOnlyBclAndNuciExtensionsAreUsed()
        {
            AssemblyName[] references = ProductionArchitecture.Assembly.GetReferencedAssemblies();
            string[] allowed = ["Microsoft.NETCore.App", "NuciExtensions", "System.Runtime", "netstandard"];

            Assert.That(references, Is.Not.Empty, "The production assembly must declare references.");

            foreach (AssemblyName reference in references)
            {
                string name = reference.Name ?? string.Empty;
                bool permitted = allowed.Any(prefix => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) ||
                    name.StartsWith("System.", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("mscorlib", StringComparison.OrdinalIgnoreCase);

                Assert.That(permitted, Is.True, $"Reference '{name}' is not in the allowed BCL/NuciExtensions set.");
            }
        }

        private static bool IsTestMethod(MethodDeclarationSyntax method)
            => method.AttributeLists.SelectMany(list => list.Attributes)
                .Any(attribute => attribute.Name.ToString().Contains("Test", StringComparison.Ordinal));
    }
}