using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

using NUnit.Framework;

using SteamGuard.TOTP.IntegrationTests.TimeSteps;

namespace SteamGuard.TOTP.IntegrationTests
{
    [TestFixture]
    public sealed class SteamGuardAlphabetCoverageTests
    {
        private const string AuthenticationCodeAlphabet = "23456789BCDFGHJKMNPQRTVWXY";
        private const string ReferenceTotpKey = "JBSWY3DPEHPK3PXP";

        [Test]
        public void GivenManyConsecutiveTimeSteps_WhenGeneratingAuthenticationCodes_ThenEveryAlphabetCharacterIsProduced()
        {
            HashSet<char> producedCharacters = [];

            for (long timeStep = 0; timeStep < 5_000; timeStep += 1)
            {
                string code = CreateSteamGuard(timeStep).GenerateAuthenticationCode(ReferenceTotpKey);

                foreach (char character in code)
                {
                    producedCharacters.Add(character);
                }
            }

            Assert.That(
                producedCharacters.OrderBy(character => character),
                Is.EqualTo(AuthenticationCodeAlphabet.OrderBy(character => character)));
        }

        [Test]
        public void GivenManyConsecutiveTimeSteps_WhenGeneratingAuthenticationCodes_ThenOnlyAlphabetCharactersAreUsed()
        {
            bool allCharactersArePermitted = Enumerable
                .Range(0, 5_000)
                .Select(index => CreateSteamGuard(index).GenerateAuthenticationCode(ReferenceTotpKey))
                .All(code => code.All(AuthenticationCodeAlphabet.Contains));

            Assert.That(allCharactersArePermitted, Is.True);
        }

        [Test]
        public void GivenManyConsecutiveTimeSteps_WhenGeneratingAuthenticationCodes_ThenEveryCodeHasFiveCharacters()
        {
            bool allCodesHaveTheExpectedLength = Enumerable
                .Range(0, 5_000)
                .Select(index => CreateSteamGuard(index).GenerateAuthenticationCode(ReferenceTotpKey))
                .All(code => code.Length == 5);

            Assert.That(allCodesHaveTheExpectedLength, Is.True);
        }

        [Test]
        public void GivenManyConsecutiveTimeSteps_WhenGeneratingAuthenticationCodes_ThenDuplicateCodesAreRare()
        {
            string[] codes = Enumerable
                .Range(0, 5_000)
                .Select(index => CreateSteamGuard(index).GenerateAuthenticationCode(ReferenceTotpKey))
                .ToArray();

            Assert.That(codes.Distinct(StringComparer.Ordinal).Count(), Is.GreaterThan(4_990));
        }

        [Test]
        public void GivenManyConsecutiveTimeSteps_WhenGeneratingAuthenticationCodes_ThenNoLowerCaseCharacterIsProduced()
        {
            bool noLowerCaseCharacterWasProduced = Enumerable
                .Range(0, 1_000)
                .Select(index => CreateSteamGuard(index).GenerateAuthenticationCode(ReferenceTotpKey))
                .All(code => code.All(character => !char.IsLower(character)));

            Assert.That(noLowerCaseCharacterWasProduced, Is.True);
        }

        [Test]
        public void GivenManyConsecutiveTimeSteps_WhenGeneratingAuthenticationCodes_ThenNoDigitZeroOrOneIsProduced()
        {
            bool noAmbiguousCharacterWasProduced = Enumerable
                .Range(0, 1_000)
                .Select(index => CreateSteamGuard(index).GenerateAuthenticationCode(ReferenceTotpKey))
                .All(code => !code.Contains('0') && !code.Contains('1'));

            Assert.That(noAmbiguousCharacterWasProduced, Is.True);
        }

        [Test]
        [TestCase(0L, "VH8YJ")]
        [TestCase(1L, "2YXGV")]
        [TestCase(2L, "7CMGR")]
        [TestCase(3L, "KRFQT")]
        [TestCase(4L, "TM3TD")]
        [TestCase(5L, "3DY92")]
        [TestCase(6L, "Q8PH7")]
        [TestCase(7L, "7CCPJ")]
        [TestCase(1000L, "56G8N")]
        [TestCase(1001L, "C4H6V")]
        [TestCase(1002L, "KJ44B")]
        [TestCase(1003L, "W6J7Q")]
        [TestCase(1004L, "MRHXY")]
        [TestCase(1005L, "HC875")]
        public void GivenASpecificTimeStep_WhenGeneratingAnAuthenticationCode_ThenTheSequentialReferenceIsReturned(
            long timeStep,
            string expectedCode)
            => Assert.That(
                CreateSteamGuard(timeStep).GenerateAuthenticationCode(ReferenceTotpKey),
                Is.EqualTo(expectedCode));

        [Test]
        public void GivenDistinctTimeSteps_WhenGeneratingAuthenticationCodes_ThenConsecutiveCodesUsuallyDiffer()
        {
            int differingPairs = 0;

            for (long timeStep = 0; timeStep < 1_000; timeStep += 1)
            {
                string currentCode = CreateSteamGuard(timeStep).GenerateAuthenticationCode(ReferenceTotpKey);
                string nextCode = CreateSteamGuard(timeStep + 1).GenerateAuthenticationCode(ReferenceTotpKey);

                if (!string.Equals(currentCode, nextCode, StringComparison.Ordinal))
                {
                    differingPairs += 1;
                }
            }

            Assert.That(differingPairs, Is.GreaterThan(990));
        }

        [Test]
        public void GivenACurrentCultureWithAForeignNumberFormat_WhenGeneratingAnAuthenticationCode_ThenTheCodeIsUnaffected()
        {
            CultureInfo originalCulture = CultureInfo.CurrentCulture;

            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
                string turkishCode = CreateSteamGuard(613).GenerateAuthenticationCode(ReferenceTotpKey);

                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                string invariantCode = CreateSteamGuard(613).GenerateAuthenticationCode(ReferenceTotpKey);

                Assert.That(turkishCode, Is.EqualTo(invariantCode));
            }
            finally
            {
                CultureInfo.CurrentCulture = originalCulture;
            }
        }

        private static SteamGuard CreateSteamGuard(long timeStep)
            => new(new FixedTimeStepProvider(timeStep));
    }
}
