using System;
using System.Linq;

using NUnit.Framework;

using SteamGuard.TOTP.IntegrationTests.TimeSteps;

namespace SteamGuard.TOTP.IntegrationTests
{
    [TestFixture]
    public sealed class SteamGuardStatelessnessTests
    {
        private const string ReferenceTotpKey = "JBSWY3DPEHPK3PXP";

        [Test]
        public void GivenASingleInstance_WhenGeneratingCodesForManyKeys_ThenNoPriorKeyInfluencesTheResult()
        {
            SteamGuard steamGuard = new(new FixedTimeStepProvider(613));

            steamGuard.GenerateAuthenticationCode("DPNAMYILQFCAOTVS32XGGV3DSX5JYSP3");
            steamGuard.GenerateAuthenticationCode("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ");
            steamGuard.GenerateAuthenticationCode("MZXW6YTBOJQXE2LTEQ");

            Assert.That(steamGuard.GenerateAuthenticationCode(ReferenceTotpKey), Is.EqualTo("TFJC6"));
        }

        [Test]
        public void GivenTwoInstancesWithDifferentProviders_WhenGeneratingCodes_ThenEachResultIsIndependent()
        {
            SteamGuard first = new(new FixedTimeStepProvider(0));
            SteamGuard second = new(new FixedTimeStepProvider(1));

            string firstCode = first.GenerateAuthenticationCode(ReferenceTotpKey);
            string secondCode = second.GenerateAuthenticationCode(ReferenceTotpKey);

            Assert.That(firstCode, Is.EqualTo("VH8YJ"));
            Assert.That(secondCode, Is.EqualTo("2YXGV"));
            Assert.That(first.GenerateAuthenticationCode(ReferenceTotpKey), Is.EqualTo(firstCode));
            Assert.That(second.GenerateAuthenticationCode(ReferenceTotpKey), Is.EqualTo(secondCode));
        }

        [Test]
        public void GivenASingleInstance_WhenGeneratingTheSameCodeRepeatedly_ThenNoStateAccumulates()
        {
            SteamGuard steamGuard = new(new FixedTimeStepProvider(613));

            string[] codes = Enumerable
                .Range(0, 1_000)
                .Select(_ => steamGuard.GenerateAuthenticationCode(ReferenceTotpKey))
                .ToArray();

            Assert.That(codes.All(code => string.Equals(code, "TFJC6", StringComparison.Ordinal)), Is.True);
        }

        [Test]
        public void GivenASingleInstance_WhenInterleavingDistinctKeys_ThenEachKeyAlwaysYieldsItsOwnCode()
        {
            SteamGuard steamGuard = new(new FixedTimeStepProvider(613));

            for (int iteration = 0; iteration < 100; iteration += 1)
            {
                Assert.That(steamGuard.GenerateAuthenticationCode("JBSWY3DPEHPK3PXP"), Is.EqualTo("TFJC6"));
                Assert.That(steamGuard.GenerateAuthenticationCode("DPNAMYILQFCAOTVS32XGGV3DSX5JYSP3"), Is.EqualTo("D57RM"));
                Assert.That(steamGuard.GenerateAuthenticationCode("MZXW6YTBOJQXE2LTEQ"), Is.EqualTo("YBGDP"));
            }
        }

        [Test]
        public void GivenAnInstanceWithAProviderThatChangesOverTime_WhenGeneratingConsecutiveCodes_ThenEachCodeReflectsTheCurrentTimeStep()
        {
            SequencedTimeStepProvider sequenced = new([0, 1, 2, 3, 4]);
            SteamGuard steamGuard = new(sequenced);
            string[] expected = ["VH8YJ", "2YXGV", "7CMGR", "KRFQT", "TM3TD"];

            for (int index = 0; index < expected.Length; index += 1)
            {
                Assert.That(steamGuard.GenerateAuthenticationCode(ReferenceTotpKey), Is.EqualTo(expected[index]));
            }
        }

        [Test]
        public void GivenTensOfThousandsOfCalls_WhenGeneratingCodes_ThenTheInstanceRemainsStable()
        {
            SteamGuard steamGuard = new(new FixedTimeStepProvider(613));
            bool everyCodeIsCorrect = true;

            for (int iteration = 0; iteration < 20_000; iteration += 1)
            {
                if (!string.Equals(steamGuard.GenerateAuthenticationCode(ReferenceTotpKey), "TFJC6", StringComparison.Ordinal))
                {
                    everyCodeIsCorrect = false;
                }
            }

            Assert.That(everyCodeIsCorrect, Is.True);
        }
    }
}
