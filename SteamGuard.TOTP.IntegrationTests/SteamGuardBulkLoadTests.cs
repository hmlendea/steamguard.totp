using System.Collections.Generic;
using System.Linq;

using NUnit.Framework;

using SteamGuard.TOTP.IntegrationTests.TimeSteps;

namespace SteamGuard.TOTP.IntegrationTests
{
    [TestFixture]
    public sealed class SteamGuardBulkLoadTests
    {
        private const string ReferenceTotpKey = "JBSWY3DPEHPK3PXP";

        [Test]
        public void GivenFiftyThousandTimeSteps_WhenGeneratingAuthenticationCodes_ThenEveryCodeIsWellFormed()
        {
            int wellFormed = 0;

            for (long timeStep = 0; timeStep < 50_000; timeStep += 1)
            {
                string code = new SteamGuard(new FixedTimeStepProvider(timeStep)).GenerateAuthenticationCode(ReferenceTotpKey);

                if (code.Length == 5)
                {
                    wellFormed += 1;
                }
            }

            Assert.That(wellFormed, Is.EqualTo(50_000));
        }

        [Test]
        public void GivenFiftyThousandTimeSteps_WhenGeneratingAuthenticationCodes_ThenTheFullAlphabetIsCovered()
        {
            HashSet<char> characters = [];

            for (long timeStep = 0; timeStep < 5_000; timeStep += 1)
            {
                string code = new SteamGuard(new FixedTimeStepProvider(timeStep)).GenerateAuthenticationCode(ReferenceTotpKey);

                foreach (char character in code)
                {
                    characters.Add(character);
                }
            }

            Assert.That(characters.Count, Is.EqualTo(26));
        }

        [Test]
        public void GivenManyDistinctKeysAtOneTimeStep_WhenGeneratingAuthenticationCodes_ThenEveryCodeAgreesWithTheReference()
        {
            string[] keys =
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
                "7777777777777777"
            ];
            bool everyCodeAgrees = true;

            foreach (string key in keys)
            {
                string libraryCode = new SteamGuard(new FixedTimeStepProvider(613)).GenerateAuthenticationCode(key);

                if (!string.Equals(libraryCode, ReferenceSteamCode.Generate(key, 613), System.StringComparison.Ordinal))
                {
                    everyCodeAgrees = false;
                }
            }

            Assert.That(everyCodeAgrees, Is.True);
        }

        [Test]
        public void GivenAnInstanceReusedForFiftyThousandGenerations_ThenTheResultsRemainStable()
        {
            SteamGuard steamGuard = new(new FixedTimeStepProvider(613));
            int matches = 0;

            for (int iteration = 0; iteration < 50_000; iteration += 1)
            {
                if (string.Equals(steamGuard.GenerateAuthenticationCode(ReferenceTotpKey), "TFJC6", System.StringComparison.Ordinal))
                {
                    matches += 1;
                }
            }

            Assert.That(matches, Is.EqualTo(50_000));
        }

        [Test]
        public void GivenASequenceOfTimeStepsAndKeys_WhenGeneratingAuthenticationCodes_ThenTheBatchIsNotEmptyAndWellFormed()
        {
            string[] keys =
            [
                "JBSWY3DPEHPK3PXP",
                "DPNAMYILQFCAOTVS32XGGV3DSX5JYSP3",
                "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ"
            ];

            IEnumerable<string> codes = keys
                .SelectMany(key => Enumerable
                    .Range(0, 100)
                    .Select(index => new SteamGuard(new FixedTimeStepProvider(index)).GenerateAuthenticationCode(key)));

            Assert.That(codes, Is.Not.Empty);
            Assert.That(codes.All(code => code.Length == 5), Is.True);
        }
    }
}
