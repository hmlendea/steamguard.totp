using System;
using System.Linq;
using System.Text.RegularExpressions;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace SteamGuard.TOTP.ArchitectureTests
{
    [TestFixture]
    public sealed class ExtendedCodingConventionTests
    {
        private static readonly Regex NullEquality = new(
            @"==\s*null\b|!=\s*null\b|(?m)^\s*//.*==\s*null",
            RegexOptions.None,
            Regex.InfiniteMatchTimeout);
        private static readonly Regex BclTypeName = new(
            @"\b(String|Int32|Int64|Int16|UInt32|UInt64|Boolean|Object|Decimal|Single|Double|Char|Byte|SByte|UInt16)\b",
            RegexOptions.None,
            Regex.InfiniteMatchTimeout);
        private static readonly Regex ChainedAssignment = new(
            @"\b(\w+)\s*=\s*\1\s*[-+]\s*\d+;",
            RegexOptions.None,
            Regex.InfiniteMatchTimeout);
        private static readonly string[] BclExceptions =
        [
            "ArgumentException", "ArgumentNullException", "ArgumentOutOfRangeException",
            "ArithmeticException", "DivideByZeroException", "FormatException",
            "InvalidOperationException", "KeyNotFoundException", "NotSupportedException",
            "OverflowException", "TimeoutException", "AuthenticationException",
            "UnauthorizedAccessException", "IOException", "Exception", "SystemException"
        ];

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNullUsesPatternsNotEquality()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                SyntaxNode root = EmbeddedSources.ParseProduction(source).GetRoot();
                bool violation = root.DescendantNodes().OfType<BinaryExpressionSyntax>()
                    .Any(expression =>
                        (expression.IsKind(SyntaxKind.EqualsExpression) || expression.IsKind(SyntaxKind.NotEqualsExpression)) &&
                        (expression.Left.ToString() == "null" || expression.Right.ToString() == "null"));

                Assert.That(violation, Is.False, $"{source}: use 'is null' / 'is not null' patterns.");
                Assert.That(NullEquality.IsMatch(EmbeddedSources.ReadProduction(source)), Is.False, $"{source}: null equality is forbidden.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenBuiltInAliasesAreUsed()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                Assert.That(BclTypeName.IsMatch(EmbeddedSources.ReadProduction(source)), Is.False, $"{source}: use C# aliases (string, int, bool...).");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenCompoundIncrementAssignmentIsUsed()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                Assert.That(ChainedAssignment.IsMatch(EmbeddedSources.ReadProduction(source)), Is.False, $"{source}: use '+= 1' / '-= 1'.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenRethrowsAreBare()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                SyntaxNode root = EmbeddedSources.ParseProduction(source).GetRoot();
                bool violation = root.DescendantNodes().OfType<CatchClauseSyntax>()
                    .SelectMany(clause => clause.Block == null ? Enumerable.Empty<ThrowStatementSyntax>() : clause.Block.DescendantNodes().OfType<ThrowStatementSyntax>())
                    .Any(statement => statement.Expression is IdentifierNameSyntax);

                Assert.That(violation, Is.False, $"{source}: rethrow with 'throw;', not 'throw exception;'.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenOnlyBclExceptionsAreThrown()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                SyntaxNode root = EmbeddedSources.ParseProduction(source).GetRoot();

                foreach (ThrowStatementSyntax statement in root.DescendantNodes().OfType<ThrowStatementSyntax>())
                {
                    ObjectCreationExpressionSyntax? creation = statement.Expression as ObjectCreationExpressionSyntax;
                    if (creation == null || creation.Type == null)
                    {
                        continue;
                    }

                    string full = creation.Type.ToString();
                    string shortName = full.Substring(full.LastIndexOf('.') + 1);
                    Assert.That(BclExceptions.Contains(shortName), Is.True, $"{source}: '{shortName}' is not a permitted BCL exception.");
                }
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoCustomExceptionTypesExist()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                SyntaxNode root = EmbeddedSources.ParseProduction(source).GetRoot();
                bool violation = root.DescendantNodes().OfType<ClassDeclarationSyntax>()
                    .Any(declaration => declaration.BaseList != null &&
                        declaration.BaseList.Types.Any(baseType => baseType.Type.ToString().EndsWith("Exception", StringComparison.Ordinal)));

                Assert.That(violation, Is.False, $"{source}: custom exception types are forbidden unless no BCL exception fits.");
            }
        }

        [Test]
        public void GivenProductionClasses_WhenChecked_ThenConcreteClassesAreSealed()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                SyntaxNode root = EmbeddedSources.ParseProduction(source).GetRoot();

                foreach (ClassDeclarationSyntax declaration in root.DescendantNodes().OfType<ClassDeclarationSyntax>())
                {
                    bool sealedOrAbstract = declaration.Modifiers.Any(modifier =>
                        modifier.IsKind(SyntaxKind.SealedKeyword) || modifier.IsKind(SyntaxKind.AbstractKeyword));

                    Assert.That(sealedOrAbstract, Is.True, $"{source}: '{declaration.Identifier.ValueText}' must be sealed unless designed for inheritance.");
                }
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenConstructorsDeclareAccessibility()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                SyntaxNode root = EmbeddedSources.ParseProduction(source).GetRoot();

                foreach (ConstructorDeclarationSyntax declaration in root.DescendantNodes().OfType<ConstructorDeclarationSyntax>())
                {
                    Assert.That(
                        declaration.Modifiers.Any(modifier =>
                            modifier.ValueText == "public" || modifier.ValueText == "internal" ||
                            modifier.ValueText == "private" || modifier.ValueText == "protected"),
                        $"{source}: constructor must declare explicit accessibility.");
                }
            }
        }

        [Test]
        public void GivenProductionTypes_WhenChecked_ThenMemberOrderIsCanonical()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                SyntaxNode root = EmbeddedSources.ParseProduction(source).GetRoot();

                foreach (TypeDeclarationSyntax declaration in root.DescendantNodes().OfType<TypeDeclarationSyntax>())
                {
                    int previous = -1;
                    foreach (MemberDeclarationSyntax member in declaration.Members)
                    {
                        int rank = member switch
                        {
                            FieldDeclarationSyntax => 0,
                            PropertyDeclarationSyntax => 1,
                            EventFieldDeclarationSyntax => 2,
                            EventDeclarationSyntax => 2,
                            ConstructorDeclarationSyntax => 3,
                            MethodDeclarationSyntax => 4,
                            _ => -1
                        };
                        if (rank < 0)
                        {
                            continue;
                        }

                        Assert.That(rank, Is.GreaterThanOrEqualTo(previous), $"{source}: member order must be fields, properties, events, constructors, methods.");
                        previous = rank;
                    }
                }
            }
        }

        [Test]
        public void GivenProductionTypes_WhenChecked_ThenConstantsPrecedeMutableFields()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                SyntaxNode root = EmbeddedSources.ParseProduction(source).GetRoot();
                bool sawMutable = false;

                foreach (FieldDeclarationSyntax field in root.DescendantNodes().OfType<FieldDeclarationSyntax>())
                {
                    bool isConstant = field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.ConstKeyword));
                    if (!isConstant)
                    {
                        sawMutable = true;
                    }

                    Assert.That(!sawMutable || isConstant == false, Is.True, $"{source}: constants must precede mutable fields.");
                    Assert.That(!(sawMutable && isConstant), Is.True, $"{source}: constants must precede mutable fields across the type.");
                }
            }
        }

        [Test]
        public void GivenProductionFields_WhenChecked_ThenConstantsUseConstForm()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                SyntaxNode root = EmbeddedSources.ParseProduction(source).GetRoot();

                foreach (FieldDeclarationSyntax field in root.DescendantNodes().OfType<FieldDeclarationSyntax>()
                    .Where(candidate => candidate.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.ConstKeyword))))
                {
                    Assert.That(
                        field.Modifiers.Any(modifier => modifier.ValueText == "private" || modifier.ValueText == "internal"),
                        $"{source}: private/internal constants use 'const'. Public constants must be constant properties.");
                    Assert.That(
                        field.Modifiers.Any(modifier => modifier.ValueText == "public"),
                        Is.False,
                        $"{source}: 'public const' is forbidden; use a public static constant property.");
                }
            }
        }

        [Test]
        public void GivenPublicApi_WhenChecked_ThenXmlSummariesArePresent()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                SyntaxNode root = EmbeddedSources.ParseProduction(source).GetRoot();
                MemberDeclarationSyntax[] members = root.DescendantNodes().OfType<MemberDeclarationSyntax>()
                    .Where(member => member is not BaseTypeDeclarationSyntax && member is not DelegateDeclarationSyntax)
                    .Where(member => member.Modifiers.Any(modifier =>
                        modifier.ValueText == "public" || modifier.ValueText == "protected"))
                    .ToArray();

                Assert.That(members, Is.Not.Empty, $"{source}: the fixture requires public members to be embedded.");

                foreach (MemberDeclarationSyntax member in members)
                {
                    string trivia = member.GetLeadingTrivia().ToString();
                    Assert.That(trivia.Contains("<summary>", StringComparison.Ordinal), Is.True, $"{source}: public member '{member.ToString().Substring(0, Math.Min(40, member.ToString().Length))}' requires an XML summary.");
                }
            }
        }

        [Test]
        public void GivenProductionProperties_WhenChecked_ThenNoInitAccessorsExist()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                SyntaxNode root = EmbeddedSources.ParseProduction(source).GetRoot();
                bool violation = root.DescendantNodes().OfType<AccessorDeclarationSyntax>()
                    .Any(accessor => accessor.IsKind(SyntaxKind.InitAccessorDeclaration));

                Assert.That(violation, Is.False, $"{source}: 'init' accessors are forbidden.");
            }
        }

        [Test]
        public void GivenProductionConditions_WhenChecked_ThenBooleanOperatorsAreNotMixed()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                SyntaxNode root = EmbeddedSources.ParseProduction(source).GetRoot();
                ExpressionSyntax[] conditions = root.DescendantNodes().OfType<IfStatementSyntax>().Select(statement => statement.Condition)
                    .Concat(root.DescendantNodes().OfType<WhileStatementSyntax>().Select(statement => statement.Condition))
                    .Where(condition => condition != null)
                    .Select(condition => condition!)
                    .ToArray();

                foreach (ExpressionSyntax condition in conditions)
                {
                    bool hasAnd = condition.DescendantNodes().OfType<BinaryExpressionSyntax>().Any(expression => expression.IsKind(SyntaxKind.LogicalAndExpression));
                    bool hasOr = condition.DescendantNodes().OfType<BinaryExpressionSyntax>().Any(expression => expression.IsKind(SyntaxKind.LogicalOrExpression));
                    int operators = condition.DescendantNodes().OfType<BinaryExpressionSyntax>()
                        .Count(expression => expression.IsKind(SyntaxKind.LogicalAndExpression) || expression.IsKind(SyntaxKind.LogicalOrExpression));

                    Assert.That(hasAnd && hasOr, Is.False, $"{source}: do not mix '&&' and '||' in one condition.");
                    Assert.That(operators, Is.LessThanOrEqualTo(2), $"{source}: boolean conditions are limited to three clauses.");
                }
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoTodoCommentsExist()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                string text = EmbeddedSources.ReadProduction(source);
                Assert.That(text.Contains("TODO", StringComparison.Ordinal), Is.False, $"{source}: TODO comments are forbidden in resolved code.");
                Assert.That(text.Contains("FIXME", StringComparison.Ordinal), Is.False, $"{source}: FIXME comments are forbidden in resolved code.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenAsyncVoidIsNotUsed()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                SyntaxNode root = EmbeddedSources.ParseProduction(source).GetRoot();
                bool violation = root.DescendantNodes().OfType<MethodDeclarationSyntax>()
                    .Any(method => method.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.AsyncKeyword)) &&
                        method.ReturnType.ToString() == "void");

                Assert.That(violation, Is.False, $"{source}: 'async void' methods are forbidden.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenCancellationTokenIsLastParameter()
        {
            foreach (string source in EmbeddedSources.ProductionSources)
            {
                SyntaxNode root = EmbeddedSources.ParseProduction(source).GetRoot();

                foreach (MethodDeclarationSyntax method in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
                {
                    ParameterSyntax[] parameters = method.ParameterList.Parameters.ToArray();
                    for (int index = 0; index < parameters.Length; index++)
                    {
                        if (parameters[index].Type != null && parameters[index].Type.ToString() == "CancellationToken")
                        {
                            Assert.That(index, Is.EqualTo(parameters.Length - 1), $"{source}: CancellationToken must be the last parameter.");
                        }
                    }
                }
            }
        }
    }
}
