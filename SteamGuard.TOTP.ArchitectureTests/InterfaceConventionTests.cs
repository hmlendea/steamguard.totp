using System.Linq;

using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace SteamGuard.TOTP.ArchitectureTests
{
    [TestFixture]
    public sealed class InterfaceConventionTests
    {
        [Test]
        public void GivenProductionInterfaces_WhenChecked_ThenNamesAndAccessibilityAreValid()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                foreach (InterfaceDeclarationSyntax declaration in EmbeddedSources.ParseProduction(source).GetRoot().DescendantNodes().OfType<InterfaceDeclarationSyntax>())
                {
                    Assert.That(declaration.Identifier.ValueText, Does.StartWith("I"), $"{source}: interface names must start with I.");
                    Assert.That(char.IsUpper(declaration.Identifier.ValueText[1]), Is.True, $"{source}: interface names must use PascalCase.");
                    Assert.That(declaration.Modifiers.Any(modifier => modifier.ValueText == "public"), Is.True, $"{source}: interfaces must declare public accessibility.");
                    Assert.That(declaration.Parent, Is.TypeOf<NamespaceDeclarationSyntax>(), $"{source}: interfaces must be colocated at namespace scope.");
                }
            }
        }

        [Test]
        public void GivenProductionInterfaces_WhenChecked_ThenMembersDeclarePublicAccessibility()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                foreach (InterfaceDeclarationSyntax declaration in EmbeddedSources.ParseProduction(source).GetRoot().DescendantNodes().OfType<InterfaceDeclarationSyntax>())
                {
                    foreach (MemberDeclarationSyntax member in declaration.Members)
                    {
                        Assert.That(member.Modifiers.Any(modifier => modifier.ValueText == "public"), Is.True, $"{source}: interface member '{member}' must explicitly declare public accessibility.");
                    }
                }
            }
        }

        [Test]
        public void GivenProductionConcreteClasses_WhenChecked_ThenPublicContractsHaveColocatedInterfaces()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                foreach (ClassDeclarationSyntax declaration in EmbeddedSources.ParseProduction(source).GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>())
                {
                    bool hasPublicInstanceMethod = declaration.Members
                        .OfType<MethodDeclarationSyntax>()
                        .Any(method => method.Modifiers.Any(modifier => modifier.ValueText == "public") && !method.Modifiers.Any(modifier => modifier.ValueText == "static"));

                    if (!hasPublicInstanceMethod)
                    {
                        continue;
                    }

                    string interfaceName = $"I{declaration.Identifier.ValueText}";

                    Assert.That(
                        declaration.BaseList?.Types.Any(type => type.Type.ToString() == interfaceName),
                        Is.True,
                        $"{source}: {declaration.Identifier.ValueText} must implement its colocated contract {interfaceName}.");
                }
            }
        }
    }
}