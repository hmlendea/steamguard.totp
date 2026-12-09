using System;
using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace SteamGuard.TOTP.ArchitectureTests
{
    [TestFixture]
    public sealed class NamespaceAndUsingConventionTests
    {
        [Test]
        public void GivenProductionSources_WhenChecked_ThenBlockNamespacesMatchTheirFolders()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                NamespaceDeclarationSyntax[] namespaces = EmbeddedSources.ParseProduction(source).GetRoot()
                    .DescendantNodes().OfType<NamespaceDeclarationSyntax>().ToArray();

                Assert.That(namespaces, Has.Length.EqualTo(1), $"{source}: exactly one block namespace is required.");
                Assert.That(namespaces[0].Name.ToString(), Is.EqualTo(EmbeddedSources.GetExpectedNamespace(source)), $"{source}: namespace must mirror its folder.");
                Assert.That(namespaces[0].Name.ToString(), Does.Not.EndWith(".Interfaces"), $"{source}: Interfaces namespaces are forbidden.");
                Assert.That(namespaces[0].Name.ToString(), Does.Not.Contain(".Interfaces."), $"{source}: Interfaces namespaces are forbidden.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenUsingsAreExternalGroupedAndOrdered()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                SyntaxNode root = EmbeddedSources.ParseProduction(source).GetRoot();
                UsingDirectiveSyntax[] usings = root.DescendantNodes().OfType<UsingDirectiveSyntax>().ToArray();

                Assert.That(usings.Any(directive => directive.GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword) || directive.StaticKeyword.IsKind(SyntaxKind.StaticKeyword)), Is.False, $"{source}: global and static usings are forbidden.");
                Assert.That(usings.All(directive => directive.Parent is CompilationUnitSyntax), Is.True, $"{source}: using directives must be declared outside the namespace.");

                string[] systemUsings = usings
                    .Select(directive => directive.Name?.ToString() ?? string.Empty)
                    .Where(name => name.StartsWith("System", StringComparison.Ordinal))
                    .ToArray();

                Assert.That(systemUsings, Is.EqualTo(systemUsings.OrderBy(name => name, StringComparer.Ordinal).ToArray()), $"{source}: System usings must be alphabetised.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoInlineFullyQualifiedBclTypesAreUsed()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                string text = EmbeddedSources.ReadProduction(source);

                Assert.That(text, Does.Not.Match(@"(?m)^\s*global\s+using\b"), $"{source}: global usings are forbidden.");
                Assert.That(text, Does.Not.Match(@"\bSystem\.(String|Int32|Int64|Boolean|Object|Byte|Char|Double|Single|Decimal|DateTime|Exception|Guid|Convert|Console|Environment|Math)\b"), $"{source}: inline fully qualified BCL types are forbidden.");
            }
        }
    }
}