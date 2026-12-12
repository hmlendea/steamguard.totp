using System;

using NUnit.Framework;

using SteamGuard.TOTP.IntegrationTests.TimeSteps;

namespace SteamGuard.TOTP.IntegrationTests
{
    [TestFixture]
    public sealed class SteamGuardConstructionTests
    {
        private const string ReferenceTotpKey = "JBSWY3DPEHPK3PXP";

        [Test]
        public void GivenTheParameterlessConstructor_WhenGeneratingAnAuthenticationCode_ThenFiveCharactersAreReturned()
            => Assert.That(
                new SteamGuard().GenerateAuthenticationCode(ReferenceTotpKey),
                Has.Length.EqualTo(5));

        [Test]
        public void GivenTheParameterlessConstructor_WhenGeneratingTwoImmediateCodes_ThenBothCodesAreValid()
        {
            SteamGuard steamGuard = new();

            string firstCode = steamGuard.GenerateAuthenticationCode(ReferenceTotpKey);
            string secondCode = steamGuard.GenerateAuthenticationCode(ReferenceTotpKey);

            Assert.That(firstCode, Has.Length.EqualTo(5));
            Assert.That(secondCode, Has.Length.EqualTo(5));
        }

        [Test]
        public void GivenAnExplicitProviderConstructor_WhenGeneratingAnAuthenticationCode_ThenTheProviderIsHonoured()
            => Assert.That(
                new SteamGuard(new FixedTimeStepProvider(613)).GenerateAuthenticationCode(ReferenceTotpKey),
                Is.EqualTo("TFJC6"));

        [Test]
        public void GivenASteamGuard_WhenInspectingItsType_ThenItIsSealed()
            => Assert.That(typeof(SteamGuard).IsSealed, Is.True);

        [Test]
        public void GivenASteamGuard_WhenInspectingItsType_ThenItImplementsTheContract()
            => Assert.That(typeof(ISteamGuard).IsAssignableFrom(typeof(SteamGuard)), Is.True);

        [Test]
        public void GivenATimeStepProvider_WhenInspectingItsType_ThenItIsSealed()
            => Assert.That(typeof(TimeStepProvider).IsSealed, Is.True);

        [Test]
        public void GivenATimeStepProvider_WhenInspectingItsType_ThenItImplementsTheContract()
            => Assert.That(typeof(ITimeStepProvider).IsAssignableFrom(typeof(TimeStepProvider)), Is.True);

        [Test]
        public void GivenTheContractTypedInstance_WhenGeneratingAnAuthenticationCode_ThenTheImplementationIsUsed()
        {
            ISteamGuard steamGuard = new SteamGuard(new FixedTimeStepProvider(613));

            Assert.That(steamGuard.GenerateAuthenticationCode(ReferenceTotpKey), Is.EqualTo("TFJC6"));
        }

        [Test]
        public void GivenTwoSteamGuardInstances_WhenComparingThem_ThenTheyAreDistinctObjects()
        {
            SteamGuard first = new(new FixedTimeStepProvider(613));
            SteamGuard second = new(new FixedTimeStepProvider(613));

            Assert.That(first, Is.Not.SameAs(second));
        }

        [Test]
        public void GivenASteamGuardConstructedWithAFixedProvider_WhenComparingToTheReferenceImplementation_ThenTheCodesMatch()
        {
            SteamGuard steamGuard = new(new FixedTimeStepProvider(55752480));

            Assert.That(
                steamGuard.GenerateAuthenticationCode("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ"),
                Is.EqualTo(ReferenceSteamCode.Generate("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ", 55752480)));
        }

        [Test]
        public void GivenThePublicAssembly_WhenInspectingTheExportableTypes_ThenTheDocumentedSurfaceIsPresent()
        {
            Type[] expected =
            [
                typeof(ISteamGuard),
                typeof(ITimeStepProvider),
                typeof(SteamGuard),
                typeof(TimeStepProvider)
            ];

            foreach (Type type in expected)
            {
                Assert.That(type.IsPublic, Is.True, $"{type.Name} must be public.");
            }
        }

        [Test]
        public void GivenATimeStepProvider_WhenReadingTheCurrentTimeStepThroughTheContract_ThenALongIsReturned()
        {
            ITimeStepProvider provider = new TimeStepProvider();

            Assert.That(provider.GetCurrentTimeStep(), Is.GreaterThanOrEqualTo(0L));
        }
    }
}
