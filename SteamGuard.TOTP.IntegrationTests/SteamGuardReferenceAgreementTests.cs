using System;
using System.Collections.Generic;
using System.Linq;

using NUnit.Framework;

using SteamGuard.TOTP.IntegrationTests.TimeSteps;

namespace SteamGuard.TOTP.IntegrationTests
{
    [TestFixture]
    public sealed class SteamGuardReferenceAgreementTests
    {
        [Test]
        public void GivenAContiguousRangeOfTimeSteps_WhenComparingToTheReferenceImplementation_ThenEveryCodeAgrees()
        {
            SteamGuard steamGuard = new(new SequencedTimeStepProvider(Enumerable.Range(0, 2_000).Select(index => (long)index)));

            for (long timeStep = 0; timeStep < 2_000; timeStep += 1)
            {
                string libraryCode = steamGuard.GenerateAuthenticationCode("JBSWY3DPEHPK3PXP");
                string referenceCode = ReferenceSteamCode.Generate("JBSWY3DPEHPK3PXP", timeStep);

                Assert.That(libraryCode, Is.EqualTo(referenceCode), $"Mismatch at time step {timeStep}.");
            }
        }

        [Test]
        public void GivenASparseRangeOfLargeTimeSteps_WhenComparingToTheReferenceImplementation_ThenEveryCodeAgrees()
        {
            long[] timeSteps =
            [
                0L,
                1L,
                999_999L,
                1_000_000L,
                2_147_483_647L,
                2_147_483_648L,
                4_294_967_295L,
                4_294_967_296L,
                1_000_000_000_000L,
                9_223_372_036_854_775_806L
            ];

            foreach (long timeStep in timeSteps)
            {
                string libraryCode = new SteamGuard(new FixedTimeStepProvider(timeStep)).GenerateAuthenticationCode("JBSWY3DPEHPK3PXP");
                string referenceCode = ReferenceSteamCode.Generate("JBSWY3DPEHPK3PXP", timeStep);

                Assert.That(libraryCode, Is.EqualTo(referenceCode), $"Mismatch at time step {timeStep}.");
            }
        }

        [Test]
        public void GivenManyDistinctKeys_WhenComparingToTheReferenceImplementation_ThenEveryCodeAgreesAtMultipleTimeSteps()
        {
            string[] totpKeys =
            [
                "JBSWY3DPEHPK3PXP",
                "DPNAMYILQFCAOTVS32XGGV3DSX5JYSP3",
                "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ",
                "MZXW6YTBOJQXE2LTEQ",
                "KRSXG5DSN5XA2Z3PNVQW2YLQ",
                "SQUTXBT56XIDXZ63UBVVMK3ORG4ZDRCF",
                "AAAAAAAA",
                "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA",
                "ZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZ",
                "2345672345672345",
                "7777777777777777",
                "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567",
                "AAAAAAAABBBBBBBB",
                "JBSWY3DPEHPK3PXPJBSWY3DP",
                "GEZDGNBVGY3TQOJQ",
                "ONSWG4TFOQ"
            ];
            long[] timeSteps = [0L, 1L, 30L, 613L, 87_391L, 55752480L, 4_294_967_296L];

            foreach (string totpKey in totpKeys)
            {
                foreach (long timeStep in timeSteps)
                {
                    string libraryCode = new SteamGuard(new FixedTimeStepProvider(timeStep)).GenerateAuthenticationCode(totpKey);
                    string referenceCode = ReferenceSteamCode.Generate(totpKey, timeStep);

                    Assert.That(libraryCode, Is.EqualTo(referenceCode), $"Mismatch for key '{totpKey}' at time step {timeStep}.");
                }
            }
        }

        [Test]
        public void GivenAContiguousRangeOfTimeStepsAndManyKeys_WhenComparingToTheReferenceImplementation_ThenNoDivergenceOccurs()
        {
            string[] totpKeys =
            [
                "JBSWY3DPEHPK3PXP",
                "DPNAMYILQFCAOTVS32XGGV3DSX5JYSP3",
                "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ",
                "MZXW6YTBOJQXE2LTEQ",
                "KRSXG5DSN5XA2Z3PNVQW2YLQ"
            ];
            int comparisons = 0;
            bool everyComparisonAgreed = true;

            foreach (string totpKey in totpKeys)
            {
                for (long timeStep = 0; timeStep < 500; timeStep += 1)
                {
                    string libraryCode = new SteamGuard(new FixedTimeStepProvider(timeStep)).GenerateAuthenticationCode(totpKey);

                    if (!string.Equals(libraryCode, ReferenceSteamCode.Generate(totpKey, timeStep), StringComparison.Ordinal))
                    {
                        everyComparisonAgreed = false;
                    }

                    comparisons += 1;
                }
            }

            Assert.That(everyComparisonAgreed, Is.True);
            Assert.That(comparisons, Is.EqualTo(2_500));
        }

        [Test]
        public void GivenBothImplementations_WhenEvaluatingAKeyThatDiscardsTrailingBits_ThenTheyAgree()
        {
            Assert.That(
                new SteamGuard(new FixedTimeStepProvider(613)).GenerateAuthenticationCode("SQUTXBT56XIDXZ63U"),
                Is.EqualTo(ReferenceSteamCode.Generate("SQUTXBT56XIDXZ63U", 613)));
        }

        [Test]
        public void GivenTheReferenceImplementation_WhenEvaluatingCodesAcrossTimeSteps_ThenEveryCodeIsFiveCharacters()
        {
            IEnumerable<string> codes = Enumerable
                .Range(0, 2_000)
                .Select(index => ReferenceSteamCode.Generate("JBSWY3DPEHPK3PXP", index));

            Assert.That(codes.All(code => code.Length == 5), Is.True);
        }

        [Test]
        public void GivenBothImplementationsUnderTheSameInputs_WhenEvaluatingCodes_ThenTheOutputSetsAreSignificantlyLarge()
        {
            HashSet<string> libraryCodes = Enumerable
                .Range(0, 2_000)
                .Select(index => new SteamGuard(new FixedTimeStepProvider(index)).GenerateAuthenticationCode("JBSWY3DPEHPK3PXP"))
                .ToHashSet(StringComparer.Ordinal);
            HashSet<string> referenceCodes = Enumerable
                .Range(0, 2_000)
                .Select(index => ReferenceSteamCode.Generate("JBSWY3DPEHPK3PXP", index))
                .ToHashSet(StringComparer.Ordinal);

            Assert.That(libraryCodes, Is.EquivalentTo(referenceCodes));
        }
    }
}
