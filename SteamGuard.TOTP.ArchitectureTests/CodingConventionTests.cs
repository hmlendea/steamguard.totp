using System;
using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace SteamGuard.TOTP.ArchitectureTests
{
    [TestFixture]
    public sealed class CodingConventionTests
    {
        [Test]
        public void GivenProductionSources_WhenChecked_ThenForbiddenSyntaxIsAbsent()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                SyntaxNode root = EmbeddedSources.ParseProduction(source).GetRoot();
                string text = EmbeddedSources.ReadProduction(source);

                Assert.That(root.DescendantNodes().OfType<VariableDeclarationSyntax>().Any(declaration => declaration.Type.IsVar), Is.False, $"{source}: var is forbidden.");
                Assert.That(root.DescendantNodes().OfType<ConditionalExpressionSyntax>(), Is.Empty, $"{source}: ternaries are forbidden.");
                Assert.That(root.DescendantNodes().OfType<BinaryExpressionSyntax>().Any(expression => expression.IsKind(SyntaxKind.CoalesceExpression)), Is.False, $"{source}: ?? is forbidden.");
                Assert.That(root.DescendantNodes().Any(node => node.IsKind(SyntaxKind.TupleType) || node.IsKind(SyntaxKind.TupleExpression)), Is.False, $"{source}: tuples are forbidden.");
                Assert.That(root.DescendantNodes().OfType<AccessorDeclarationSyntax>().Any(accessor => accessor.IsKind(SyntaxKind.InitAccessorDeclaration)), Is.False, $"{source}: init accessors are forbidden.");
                Assert.That(root.DescendantNodes().OfType<TypeDeclarationSyntax>().Any(type => type.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PartialKeyword))), Is.False, $"{source}: partial types require an approved generator exception.");
                Assert.That(text, Does.Not.Match(@"(?m)^\s*#nullable\s+"), $"{source}: nullable directives are forbidden.");
                Assert.That(text, Does.Not.Match(@"(?m)^\s*#(end)?region\b"), $"{source}: regions are forbidden.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenAccessibilityAndControlFlowAreExplicit()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                SyntaxNode root = EmbeddedSources.ParseProduction(source).GetRoot();
                SyntaxKind[] accessibility =
                [
                    SyntaxKind.PublicKeyword,
                    SyntaxKind.InternalKeyword,
                    SyntaxKind.PrivateKeyword,
                    SyntaxKind.ProtectedKeyword
                ];

                Assert.That(root.DescendantNodes().OfType<TypeDeclarationSyntax>().Any(type => !type.Modifiers.Any(modifier => accessibility.Contains(modifier.Kind()))), Is.False, $"{source}: type accessibility must be explicit.");
                Assert.That(root.DescendantNodes().OfType<MethodDeclarationSyntax>().Any(method => !method.Modifiers.Any(modifier => accessibility.Contains(modifier.Kind()))), Is.False, $"{source}: method accessibility must be explicit.");
                Assert.That(root.DescendantNodes().OfType<IfStatementSyntax>().Any(statement => statement.Statement is not BlockSyntax), Is.False, $"{source}: if bodies need braces.");
                Assert.That(root.DescendantNodes().OfType<ForStatementSyntax>().Any(statement => statement.Statement is not BlockSyntax), Is.False, $"{source}: for bodies need braces.");
                Assert.That(root.DescendantNodes().OfType<ForEachStatementSyntax>().Any(statement => statement.Statement is not BlockSyntax), Is.False, $"{source}: foreach bodies need braces.");
                Assert.That(root.DescendantNodes().OfType<WhileStatementSyntax>().Any(statement => statement.Statement is not BlockSyntax), Is.False, $"{source}: while bodies need braces.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenParameterAndFieldRulesAreSatisfied()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                SyntaxNode root = EmbeddedSources.ParseProduction(source).GetRoot();

                Assert.That(root.DescendantNodes().OfType<BaseMethodDeclarationSyntax>().Any(method => method.ParameterList.Parameters.Count > 7), Is.False, $"{source}: methods may have at most seven parameters.");
                Assert.That(root.DescendantNodes().OfType<AnonymousFunctionExpressionSyntax>().Any(lambda => GetLambdaParameterCount(lambda) > 7), Is.False, $"{source}: lambdas may have at most seven parameters.");
                Assert.That(root.DescendantNodes().OfType<ParameterSyntax>().Any(parameter => parameter.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.RefKeyword) || modifier.IsKind(SyntaxKind.OutKeyword))), Is.False, $"{source}: ref and out parameters are forbidden.");
                Assert.That(root.DescendantNodes().OfType<ParameterSyntax>().Any(parameter => parameter.Default is not null), Is.False, $"{source}: optional parameters are forbidden.");
                Assert.That(root.DescendantNodes().OfType<FieldDeclarationSyntax>().SelectMany(field => field.Declaration.Variables).Any(variable => variable.Identifier.ValueText.StartsWith("_", StringComparison.Ordinal)), Is.False, $"{source}: private fields may not use underscore prefixes.");
            }
        }

        private static int GetLambdaParameterCount(AnonymousFunctionExpressionSyntax lambda)
        {
            ParenthesizedLambdaExpressionSyntax? parenthesized = lambda as ParenthesizedLambdaExpressionSyntax;
            return parenthesized is null ? 1 : parenthesized.ParameterList.Parameters.Count;
        }
    }
}
