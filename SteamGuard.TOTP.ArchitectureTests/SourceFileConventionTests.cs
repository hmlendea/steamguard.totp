using System;
using System.Collections.Generic;
using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace SteamGuard.TOTP.ArchitectureTests
{
    [TestFixture]
    public sealed class SourceFileConventionTests
    {
        [Test]
        public void GivenProductionSources_WhenChecked_ThenEveryFileHasOneMatchingType()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                IReadOnlyList<string> declaredTypes = GetDeclaredTypeNames(source);

                Assert.That(declaredTypes, Has.Count.EqualTo(1), $"{source}: exactly one type is required.");
                Assert.That(declaredTypes[0], Is.EqualTo(EmbeddedSources.GetStem(source)), $"{source}: type and file names must match.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoNestedTypesOrTopLevelStatementsExist()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                SyntaxNode root = EmbeddedSources.ParseProduction(source).GetRoot();

                Assert.That(root.DescendantNodes().OfType<BaseTypeDeclarationSyntax>().Any(declaration => declaration.Parent is TypeDeclarationSyntax), Is.False, $"{source}: nested types are forbidden.");
                Assert.That(root.DescendantNodes().OfType<GlobalStatementSyntax>(), Is.Empty, $"{source}: top-level statements are forbidden.");
            }
        }

        private static IReadOnlyList<string> GetDeclaredTypeNames(string source)
        {
            SyntaxNode root = EmbeddedSources.ParseProduction(source).GetRoot();
            IEnumerable<string> types = root.DescendantNodes().OfType<BaseTypeDeclarationSyntax>().Select(type => type.Identifier.ValueText);
            IEnumerable<string> delegates = root.DescendantNodes().OfType<DelegateDeclarationSyntax>().Select(declaration => declaration.Identifier.ValueText);

            return types.Concat(delegates).ToArray();
        }
    }
}
