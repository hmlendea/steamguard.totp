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
    public sealed class CollectionAndApiSurfaceConventionTests
    {
        private static readonly string[] ForbiddenPublicCollectionPrefixes =
        [
            "List<", "IList<", "IReadOnlyList<", "ICollection<", "HashSet<", "Dictionary<", "Collection<"
        ];

        [Test]
        public void GivenProductionMethods_WhenChecked_ThenPublicCollectionSignaturesUseIEnumerable()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                SyntaxNode root = EmbeddedSources.ParseProduction(source).GetRoot();
                MethodDeclarationSyntax[] methods = root.DescendantNodes().OfType<MethodDeclarationSyntax>()
                    .Where(method => method.Modifiers.Any(modifier => modifier.ValueText == "public" || modifier.ValueText == "protected"))
                    .ToArray();

                foreach (MethodDeclarationSyntax method in methods)
                {
                    AssertContractType(method.ReturnType.ToString(), source, method.Identifier.ValueText);
                    foreach (ParameterSyntax parameter in method.ParameterList.Parameters)
                    {
                        AssertContractType(parameter.Type == null ? string.Empty : parameter.Type.ToString(), source, parameter.Identifier.ValueText);
                    }
                }
            }
        }

        [Test]
        public void GivenProductionAssembly_WhenInspectingTypes_ThenNoControllerOrHandlerTypesExist()
        {
            string[] offenders = ProductionArchitecture.Assembly.GetTypes()
                .Select(type => type.Name)
                .Where(name => name.EndsWith("Controller", StringComparison.Ordinal) ||
                    name.EndsWith("Handler", StringComparison.Ordinal) ||
                    name.EndsWith("Repository", StringComparison.Ordinal) ||
                    name.EndsWith("Middleware", StringComparison.Ordinal))
                .ToArray();

            Assert.That(offenders, Is.Empty, "This library must not expose controllers, handlers, repositories or middleware.");
        }

        [Test]
        public void GivenProductionAssembly_WhenInspectingTypes_ThenNoEnumTypesExist()
        {
            Assert.That(
                ProductionArchitecture.Assembly.GetTypes().Where(type => type.IsEnum),
                Is.Empty,
                "Enum types are inapplicable here; enumeration classes would be required if string-serialised values were introduced.");
        }

        [Test]
        public void GivenProductionAssembly_WhenCheckingDependencies_ThenNoWebOrPersistenceTypesAreUsed()
        {
            IObjectProvider<IType> production = Types().That().ResideInNamespace("SteamGuard.TOTP");
            Assert.That(production.GetObjects(ProductionArchitecture.Model), Is.Not.Empty, "Production selector must match.");

            Types().That().ResideInNamespace("SteamGuard.TOTP")
                .Should().NotDependOnAny(Types().That().ResideInNamespace("Microsoft.AspNetCore"))
                .Because("production code must not depend on ASP.NET Core")
                .Check(ProductionArchitecture.Model);
            Types().That().ResideInNamespace("SteamGuard.TOTP")
                .Should().NotDependOnAny(Types().That().ResideInNamespace("Microsoft.EntityFrameworkCore"))
                .Because("production code must not depend on Entity Framework")
                .Check(ProductionArchitecture.Model);
            Types().That().ResideInNamespace("SteamGuard.TOTP")
                .Should().NotDependOnAny(Types().That().ResideInNamespace("Amazon.DynamoDBv2"))
                .Because("production code must not depend on DynamoDB")
                .Check(ProductionArchitecture.Model);
        }

        [Test]
        public void GivenProductionAssembly_WhenCheckingDependencies_ThenNoTestFrameworkTypesAreUsed()
        {
            Types().That().ResideInNamespace("SteamGuard.TOTP")
                .Should().NotDependOnAny(Types().That().ResideInNamespace("NUnit"))
                .Because("production code must not depend on NUnit")
                .Check(ProductionArchitecture.Model);
            Types().That().ResideInNamespace("SteamGuard.TOTP")
                .Should().NotDependOnAny(Types().That().ResideInNamespace("Moq"))
                .Because("production code must not depend on Moq")
                .Check(ProductionArchitecture.Model);
        }

        [Test]
        public void GivenProductionTypes_WhenInspectingSurface_ThenPublicMembersAreNotFields()
        {
            foreach (Type type in ProductionArchitecture.Assembly.GetExportedTypes())
            {
                Assert.That(
                    type.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static).Where(field => !field.IsLiteral),
                    Is.Empty,
                    $"{type.FullName}: public members must be properties/methods, not mutable fields.");
            }
        }

        [Test]
        public void GivenProductionTypes_WhenInspectingSurface_ThenNoPublicStaticMutableStateExists()
        {
            foreach (Type type in ProductionArchitecture.Assembly.GetExportedTypes())
            {
                foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
                {
                    Assert.That(field.IsLiteral || field.IsInitOnly, Is.True, $"{type.FullName}.{field.Name}: public static fields must be constant or readonly.");
                }
            }
        }

        private static void AssertContractType(string type, string source, string memberName)
        {
            foreach (string prefix in ForbiddenPublicCollectionPrefixes)
            {
                Assert.That(type.StartsWith(prefix, StringComparison.Ordinal), Is.False, $"{source}: '{memberName}' must use IEnumerable<T>, not '{type}'.");
            }
        }
    }
}