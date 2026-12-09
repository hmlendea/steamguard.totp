using System;
using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace SteamGuard.TOTP.ArchitectureTests
{
    [TestFixture]
    public sealed class TestSourceConventionTests
    {
        [Test]
        public void GivenUnitTestSources_WhenChecked_ThenFixturesAndTestsAreDeclared()
        {
            foreach (string source in EmbeddedSources.UnitTestSources)
            {
                ClassDeclarationSyntax[] classes = EmbeddedSources.ParseUnitTest(source).GetRoot()
                    .DescendantNodes().OfType<ClassDeclarationSyntax>().ToArray();

                foreach (ClassDeclarationSyntax declaration in classes.Where(IsFixture))
                {
                    Assert.That(declaration.Identifier.ValueText, Does.EndWith("Tests"), $"{source}: fixture names must end with Tests.");
                    Assert.That(declaration.Members.OfType<MethodDeclarationSyntax>().Any(IsTest), Is.True, $"{source}: fixtures must declare tests.");
                }
            }
        }

        [Test]
        public void GivenUnitTestSources_WhenChecked_ThenEveryTestAssertsOrVerifies()
        {
            foreach (string source in EmbeddedSources.UnitTestSources)
            {
                foreach (MethodDeclarationSyntax method in EmbeddedSources.ParseUnitTest(source).GetRoot()
                    .DescendantNodes().OfType<MethodDeclarationSyntax>().Where(IsTest))
                {
                    Assert.That(
                        method.DescendantNodes().OfType<InvocationExpressionSyntax>().Any(invocation => IsAssertion(invocation.Expression.ToString())),
                        Is.True,
                        $"{source}: {method.Identifier.ValueText} requires an assertion or a mock verification.");
                }
            }
        }

        [Test]
        public void GivenUnitTestSources_WhenChecked_ThenNonPublicMembersAreNeverReflectedOver()
        {
            foreach (string source in EmbeddedSources.UnitTestSources)
            {
                foreach (MethodDeclarationSyntax method in EmbeddedSources.ParseUnitTest(source).GetRoot()
                    .DescendantNodes().OfType<MethodDeclarationSyntax>())
                {
                    bool usesNonPublicReflection = method.DescendantNodes()
                        .OfType<InvocationExpressionSyntax>()
                        .Any(IsNonPublicReflection);

                    Assert.That(
                        usesNonPublicReflection,
                        Is.False,
                        $"{source}: {method.Identifier.ValueText} must not reflect over non-public members.");
                }
            }
        }

        [Test]
        public void GivenUnitTestSources_WhenChecked_ThenInternalsVisibilityIsNotRequested()
        {
            foreach (string source in EmbeddedSources.UnitTestSources)
            {
                Assert.That(EmbeddedSources.ReadUnitTest(source), Does.Not.Contain("InternalsVisibleTo"), $"{source}: tests must not require InternalsVisibleTo.");
            }
        }

        private static bool IsFixture(ClassDeclarationSyntax declaration)
            => declaration.AttributeLists.SelectMany(list => list.Attributes)
                .Any(attribute => attribute.Name.ToString().Contains("TestFixture", StringComparison.Ordinal)) ||
                declaration.Members.OfType<MethodDeclarationSyntax>().Any(IsTest);

        private static bool IsTest(MethodDeclarationSyntax method)
            => method.AttributeLists.SelectMany(list => list.Attributes)
                .Any(attribute => attribute.Name.ToString().Contains("Test", StringComparison.Ordinal));

        private static bool IsAssertion(string invocationExpression)
            => invocationExpression.Contains("Assert", StringComparison.Ordinal) ||
                invocationExpression.Contains("Verify", StringComparison.Ordinal);

        private static bool IsNonPublicReflection(InvocationExpressionSyntax invocation)
        {
            string expression = invocation.Expression.ToString();
            bool isMemberLookup = expression.Contains(".GetMethod", StringComparison.Ordinal) ||
                expression.Contains(".GetProperty", StringComparison.Ordinal) ||
                expression.Contains(".GetField", StringComparison.Ordinal) ||
                expression.Contains(".GetNestedType", StringComparison.Ordinal);

            return isMemberLookup &&
                invocation.ArgumentList.Arguments.Any(argument => argument.ToString().Contains("NonPublic", StringComparison.Ordinal));
        }
    }
}