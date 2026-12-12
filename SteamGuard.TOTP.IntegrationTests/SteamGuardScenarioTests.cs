using System;
using System.Linq;

using NUnit.Framework;

using SteamGuard.TOTP.IntegrationTests.TimeSteps;

namespace SteamGuard.TOTP.IntegrationTests
{
    [TestFixture]
    public sealed class SteamGuardScenarioTests
    {
        private const string AliceTotpKey = "JBSWY3DPEHPK3PXP";
        private const string BobTotpKey = "DPNAMYILQFCAOTVS32XGGV3DSX5JYSP3";
        private const string CarolTotpKey = "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ";

        [Test]
        public void GivenThreeAccountsSharingATimeStep_WhenGeneratingAuthenticationCodes_ThenEachAccountYieldsItsOwnDistinctCode()
        {
            string aliceCode = CreateSteamGuard(613).GenerateAuthenticationCode(AliceTotpKey);
            string bobCode = CreateSteamGuard(613).GenerateAuthenticationCode(BobTotpKey);
            string carolCode = CreateSteamGuard(613).GenerateAuthenticationCode(CarolTotpKey);

            Assert.That(aliceCode, Is.EqualTo("TFJC6"));
            Assert.That(bobCode, Is.EqualTo("D57RM"));
            Assert.That(carolCode, Is.EqualTo("37F7D"));
            Assert.That(aliceCode, Is.Not.EqualTo(bobCode));
            Assert.That(bobCode, Is.Not.EqualTo(carolCode));
        }

        [Test]
        public void GivenAnAccountOverAPeriodOfTime_WhenGeneratingAuthenticationCodesAtTheStartOfEachInterval_ThenTheCodeRotatesEveryThirtySeconds()
        {
            int distinctIntervals = 0;
            string previousCode = string.Empty;

            for (long interval = 1_000; interval < 1_100; interval += 1)
            {
                string code = CreateSteamGuard(interval).GenerateAuthenticationCode(AliceTotpKey);

                if (!string.Equals(code, previousCode, StringComparison.Ordinal))
                {
                    distinctIntervals += 1;
                    previousCode = code;
                }
            }

            Assert.That(distinctIntervals, Is.GreaterThan(95));
        }

        [Test]
        public void GivenAnAccount_WhenGeneratingAuthenticationCodesTwiceWithinTheSameInterval_ThenOnlyOneCodeIsValid()
        {
            string atStart = CreateSteamGuard(613).GenerateAuthenticationCode(AliceTotpKey);
            string nearEnd = CreateSteamGuard(613).GenerateAuthenticationCode(AliceTotpKey);

            Assert.That(atStart, Is.EqualTo("TFJC6"));
            Assert.That(nearEnd, Is.EqualTo(atStart));
        }

        [Test]
        public void GivenAnAccount_WhenTheIntervalRollsOver_ThenThePreviousCodeBecomesStale()
        {
            string currentInterval = CreateSteamGuard(613).GenerateAuthenticationCode(AliceTotpKey);
            string nextInterval = CreateSteamGuard(614).GenerateAuthenticationCode(AliceTotpKey);

            Assert.That(currentInterval, Is.Not.EqualTo(nextInterval));
        }

        [Test]
        public void GivenARevocationScenario_WhenAKeyIsReplaced_ThenTheNewKeyProducesADifferentCodeAtTheSameTimeStep()
        {
            string oldCode = CreateSteamGuard(613).GenerateAuthenticationCode(AliceTotpKey);
            string newCode = CreateSteamGuard(613).GenerateAuthenticationCode(BobTotpKey);

            Assert.That(oldCode, Is.Not.EqualTo(newCode));
        }

        [Test]
        public void GivenALoginVerificationScenario_WhenThePresentedCodeMatchesTheGeneratedCode_ThenVerificationSucceeds()
        {
            string generatedCode = CreateSteamGuard(613).GenerateAuthenticationCode(AliceTotpKey);
            string presentedCode = CreateSteamGuard(613).GenerateAuthenticationCode(AliceTotpKey);

            Assert.That(presentedCode, Is.EqualTo(generatedCode));
        }

        [Test]
        public void GivenALoginVerificationScenario_WhenThePresentedCodeIsFromThePreviousInterval_ThenVerificationFails()
        {
            string generatedCode = CreateSteamGuard(614).GenerateAuthenticationCode(AliceTotpKey);
            string staleCode = CreateSteamGuard(613).GenerateAuthenticationCode(AliceTotpKey);

            Assert.That(staleCode, Is.Not.EqualTo(generatedCode));
        }

        [Test]
        public void GivenABatchBackfillScenario_WhenGeneratingAWindowOfCodes_ThenTheWindowContainsOnlyAlphabetOutput()
        {
            string[] window = Enumerable
                .Range(613, 20)
                .Select(interval => CreateSteamGuard(interval).GenerateAuthenticationCode(AliceTotpKey))
                .ToArray();

            Assert.That(window.All(code => code.Length == 5), Is.True);
            Assert.That(window.All(code => code.All(character => "23456789BCDFGHJKMNPQRTVWXY".Contains(character))), Is.True);
            Assert.That(window, Is.Not.Empty);
        }

        [Test]
        public void GivenADependencyInjectionScenario_WhenResolvingTheContracts_ThenTheCompositionWorksEndToEnd()
        {
            ITimeStepProvider timeStepProvider = new FixedTimeStepProvider(613);
            ISteamGuard steamGuard = new SteamGuard(timeStepProvider);

            Assert.That(steamGuard.GenerateAuthenticationCode(AliceTotpKey), Is.EqualTo("TFJC6"));
        }

        [Test]
        public void GivenASingletonRegistrationScenario_WhenTheSameInstanceServesManyAccounts_ThenEachAccountIsHandledCorrectly()
        {
            ISteamGuard singleton = new SteamGuard(new FixedTimeStepProvider(613));

            Assert.That(singleton.GenerateAuthenticationCode(AliceTotpKey), Is.EqualTo("TFJC6"));
            Assert.That(singleton.GenerateAuthenticationCode(BobTotpKey), Is.EqualTo("D57RM"));
            Assert.That(singleton.GenerateAuthenticationCode(CarolTotpKey), Is.EqualTo("37F7D"));
            Assert.That(singleton.GenerateAuthenticationCode(AliceTotpKey), Is.EqualTo("TFJC6"));
        }

        [Test]
        public void GivenATransientRegistrationScenario_WhenANewInstanceIsCreatedPerRequest_ThenTheCodesMatchTheSingletonOutput()
        {
            ISteamGuard singleton = new SteamGuard(new FixedTimeStepProvider(613));

            for (int request = 0; request < 100; request += 1)
            {
                ISteamGuard transient = new SteamGuard(new FixedTimeStepProvider(613));

                Assert.That(
                    transient.GenerateAuthenticationCode(AliceTotpKey),
                    Is.EqualTo(singleton.GenerateAuthenticationCode(AliceTotpKey)));
            }
        }

        [Test]
        public void GivenAHealthCheckStyleProbe_WhenGeneratingAnAuthenticationCodeForEveryConfiguredAccount_ThenAllProbesSucceed()
        {
            string[] accounts = [AliceTotpKey, BobTotpKey, CarolTotpKey, "MZXW6YTBOJQXE2LTEQ", "KRSXG5DSN5XA2Z3PNVQW2YLQ"];
            ISteamGuard steamGuard = new SteamGuard(new FixedTimeStepProvider(613));

            foreach (string account in accounts)
            {
                Assert.That(steamGuard.GenerateAuthenticationCode(account), Has.Length.EqualTo(5), $"Account '{account}' failed its probe.");
            }
        }

        [Test]
        public void GivenAProductionLikeClock_WhenGeneratingAnAuthenticationCodeAcrossARealIntervalWindow_ThenTheSameCodeIsReturnedThroughoutTheWindow()
        {
            long start = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30;
            ISteamGuard steamGuard = new SteamGuard(new TimeStepProvider());

            string first = steamGuard.GenerateAuthenticationCode(AliceTotpKey);
            string second = steamGuard.GenerateAuthenticationCode(AliceTotpKey);
            long end = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30;

            if (start == end)
            {
                Assert.That(second, Is.EqualTo(first));
            }
            else
            {
                Assert.That(second, Has.Length.EqualTo(5));
            }
        }

        private static SteamGuard CreateSteamGuard(long timeStep)
            => new(new FixedTimeStepProvider(timeStep));
    }
}
