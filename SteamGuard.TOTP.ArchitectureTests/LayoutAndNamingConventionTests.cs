using System;
using System.Linq;
using System.Text.RegularExpressions;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace SteamGuard.TOTP.ArchitectureTests
{
    [TestFixture]
    public sealed class LayoutAndNamingConventionTests
    {
        private static readonly Regex BlankBeforeCloser = new(
            @"(?m)^[ \t]*\r?\n[ \t]*[}\]\)]",
            RegexOptions.None,
            Regex.InfiniteMatchTimeout);
        private static readonly Regex XmlSpacedEquals = new(
            @"(?m)^\s*///.*(?:name|cref)\s+=\s+""",
            RegexOptions.None,
            Regex.InfiniteMatchTimeout);
        private static readonly string[] BooleanPrefixes = ["Is", "Has", "Does", "Are", "Was", "Were", "Can"];

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoBlankLineBeforeClosingDelimiters()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                Assert.That(BlankBeforeCloser.IsMatch(EmbeddedSources.ReadProduction(source)), Is.False, $"{source}: no blank line before '}}', ']' or ')'.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenExactlyOneBlankLineBetweenUsingsAndNamespace()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                string[] lines = EmbeddedSources.ReadProduction(source).Replace("\r\n", "\n").Split('\n');
                int namespaceIndex = Array.FindIndex(lines, line => line.StartsWith("namespace ", StringComparison.Ordinal));
                if (namespaceIndex < 0)
                {
                    continue;
                }

                int blankCount = 0;
                for (int index = namespaceIndex - 1; index >= 0 && string.IsNullOrWhiteSpace(lines[index]); index--)
                {
                    blankCount++;
                }

                bool hasUsingAbove = namespaceIndex - blankCount - 1 >= 0 &&
                    lines[namespaceIndex - blankCount - 1].StartsWith("using ", StringComparison.Ordinal);

                if (hasUsingAbove)
                {
                    Assert.That(blankCount, Is.EqualTo(1), $"{source}: exactly one blank line between usings and namespace.");
                }
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoTripleBlankLinesExist()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                string text = EmbeddedSources.ReadProduction(source).Replace("\r\n", "\n");
                Assert.That(text.Contains("\n\n\n", StringComparison.Ordinal), Is.False, $"{source}: never more than one consecutive blank line.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenXmlAttributeEqualsIsUnspaced()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                Assert.That(XmlSpacedEquals.IsMatch(EmbeddedSources.ReadProduction(source)), Is.False, $"{source}: XML documentation attributes use no spaces around '='.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenPrivateFieldsAreCamelCaseWithoutUnderscore()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                SyntaxNode root = EmbeddedSources.ParseProduction(source).GetRoot();

                foreach (FieldDeclarationSyntax field in root.DescendantNodes().OfType<FieldDeclarationSyntax>()
                    .Where(candidate => candidate.Modifiers.Any(modifier => modifier.ValueText == "private"))
                    .Where(candidate => !candidate.Modifiers.Any(modifier => modifier.ValueText == "const" || modifier.ValueText == "static")))
                {
                    foreach (VariableDeclaratorSyntax variable in field.Declaration.Variables)
                    {
                        string name = variable.Identifier.ValueText;
                        Assert.That(name.StartsWith("_", StringComparison.Ordinal), Is.False, $"{source}: field '{name}' must not use an underscore prefix.");
                        Assert.That(char.IsLower(name[0]), Is.True, $"{source}: private field '{name}' must be camelCase.");
                    }
                }
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenPublicMembersArePascalCase()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                SyntaxNode root = EmbeddedSources.ParseProduction(source).GetRoot();
                string[] names = root.DescendantNodes().OfType<MethodDeclarationSyntax>()
                    .Where(method => method.Modifiers.Any(modifier => modifier.ValueText == "public" || modifier.ValueText == "protected"))
                    .Select(method => method.Identifier.ValueText)
                    .Concat(root.DescendantNodes().OfType<PropertyDeclarationSyntax>()
                        .Where(property => property.Modifiers.Any(modifier => modifier.ValueText == "public" || modifier.ValueText == "protected"))
                        .Select(property => property.Identifier.ValueText))
                    .ToArray();

                foreach (string name in names)
                {
                    Assert.That(char.IsUpper(name[0]), Is.True, $"{source}: public/protected member '{name}' must begin uppercase.");
                }
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenBooleanNamesUseApprovedPrefixes()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                SyntaxNode root = EmbeddedSources.ParseProduction(source).GetRoot();
                VariableDeclarationSyntax[] boolDeclarations = root.DescendantNodes().OfType<VariableDeclarationSyntax>()
                    .Where(declaration => declaration.Type.ToString() == "bool")
                    .ToArray();

                foreach (VariableDeclarationSyntax declaration in boolDeclarations)
                {
                    foreach (VariableDeclaratorSyntax variable in declaration.Variables)
                    {
                        string name = variable.Identifier.ValueText;
                        bool approved = BooleanPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal));
                        Assert.That(approved, Is.True, $"{source}: boolean '{name}' must start with Is/Has/Does/Are/Was/Were/Can; never flag/check/result.");
                        Assert.That(name == "flag" || name == "check" || name == "result", Is.False, $"{source}: boolean '{name}' uses a forbidden generic name.");
                    }
                }
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenLinesEndWithoutExpressionBodies()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                string[] lines = EmbeddedSources.ReadProduction(source).Replace("\r\n", "\n").Split('\n');
                bool violation = lines.Any(line => line.TrimEnd().EndsWith("=>", StringComparison.Ordinal));

                Assert.That(violation, Is.False, $"{source}: never end a line with '=>'; it begins the continuation line.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenUsingsAreFullyAlphabetised()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                SyntaxNode root = EmbeddedSources.ParseProduction(source).GetRoot();
                string[] usings = root.DescendantNodes().OfType<UsingDirectiveSyntax>()
                    .Select(directive => directive.Name == null ? string.Empty : directive.Name.ToString())
                    .ToArray();

                string[] expected = usings
                    .OrderBy(name => UsingGroupRank(name))
                    .ThenBy(name => name, StringComparer.Ordinal)
                    .ToArray();

                Assert.That(usings, Is.EqualTo(expected), $"{source}: using directives must be grouped (System, Microsoft, third-party, solution) and alphabetised within each group.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoCommentedOutCodeSnippetsExist()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                string[] lines = EmbeddedSources.ReadProduction(source).Replace("\r\n", "\n").Split('\n');
                bool violation = lines.Any(line =>
                {
                    string trimmed = line.TrimStart();
                    return trimmed.StartsWith("//", StringComparison.Ordinal) &&
                        (trimmed.Contains("();", StringComparison.Ordinal) || trimmed.Contains(" = new", StringComparison.Ordinal) ||
                         trimmed.Contains("return ", StringComparison.Ordinal));
                });

                Assert.That(violation, Is.False, $"{source}: commented-out code is forbidden.");
            }
        }

        private static int UsingGroupRank(string name)
        {
            if (name.StartsWith("System", StringComparison.Ordinal))
            {
                return 0;
            }

            if (name.StartsWith("Microsoft", StringComparison.Ordinal))
            {
                return 1;
            }

            if (name.StartsWith("SteamGuard", StringComparison.Ordinal))
            {
                return 3;
            }

            return 2;
        }
    }
}