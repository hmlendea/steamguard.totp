using System;
using System.Collections.Generic;
using System.Linq;

using NUnit.Framework;

using SteamGuard.TOTP.IntegrationTests.TimeSteps;

namespace SteamGuard.TOTP.IntegrationTests
{
    [TestFixture]
    public sealed class SteamGuardRandomisedAgreementTests
    {
        private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        private const int RandomSeed = 20261209;

        [Test]
        public void GivenTwoThousandRandomKeysAndTimeSteps_WhenComparingToTheReferenceImplementation_ThenEveryCodeAgrees()
        {
            Random random = new(RandomSeed);
            int comparisons = 0;
            bool everyComparisonAgreed = true;

            for (int iteration = 0; iteration < 2_000; iteration += 1)
            {
                string totpKey = BuildRandomKey(random, random.Next(1, 65));
                long timeStep = BuildRandomTimeStep(random);

                string libraryCode = new SteamGuard(new FixedTimeStepProvider(timeStep)).GenerateAuthenticationCode(totpKey);

                if (!string.Equals(libraryCode, ReferenceSteamCode.Generate(totpKey, timeStep), StringComparison.Ordinal))
                {
                    everyComparisonAgreed = false;
                }

                comparisons += 1;
            }

            Assert.That(everyComparisonAgreed, Is.True);
            Assert.That(comparisons, Is.EqualTo(2_000));
        }

        [Test]
        public void GivenTwoThousandRandomKeysAndTimeSteps_WhenGeneratingAuthenticationCodes_ThenEveryCodeIsFiveCharacterAlphabetOutput()
        {
            Random random = new(RandomSeed);
            HashSet<string> codes = [];

            for (int iteration = 0; iteration < 2_000; iteration += 1)
            {
                string totpKey = BuildRandomKey(random, random.Next(1, 65));
                long timeStep = BuildRandomTimeStep(random);

                codes.Add(new SteamGuard(new FixedTimeStepProvider(timeStep)).GenerateAuthenticationCode(totpKey));
            }

            Assert.That(codes.All(code => code.Length == 5), Is.True);
            Assert.That(codes.All(code => code.All(character => "23456789BCDFGHJKMNPQRTVWXY".Contains(character))), Is.True);
        }

        [Test]
        public void GivenTheSameRandomSeed_WhenGeneratingAuthenticationCodesTwice_ThenBothRunsProduceTheSameCodes()
        {
            string[] firstRun = BuildRandomCodeSequence();
            string[] secondRun = BuildRandomCodeSequence();

            Assert.That(firstRun, Is.EqualTo(secondRun));
        }

        [Test]
        public void GivenTheSameRandomSeed_WhenGeneratingAuthenticationCodes_ThenEveryCodeIsWellFormed()
        {
            string[] codes = BuildRandomCodeSequence();

            Assert.That(codes, Is.Not.Empty);
            Assert.That(codes.All(code => code.Length == 5), Is.True);
        }

        private static string[] BuildRandomCodeSequence()
        {
            Random random = new(RandomSeed);
            string[] codes = new string[500];

            for (int index = 0; index < codes.Length; index += 1)
            {
                string totpKey = BuildRandomKey(random, 16);
                long timeStep = index;

                codes[index] = new SteamGuard(new FixedTimeStepProvider(timeStep)).GenerateAuthenticationCode(totpKey);
            }

            return codes;
        }

        private static string BuildRandomKey(Random random, int length)
        {
            char[] characters = new char[length];

            for (int index = 0; index < length; index += 1)
            {
                characters[index] = Base32Alphabet[random.Next(Base32Alphabet.Length)];
            }

            return new string(characters);
        }

        private static long BuildRandomTimeStep(Random random)
            => random.NextInt64(0, long.MaxValue / 2);
    }
}
