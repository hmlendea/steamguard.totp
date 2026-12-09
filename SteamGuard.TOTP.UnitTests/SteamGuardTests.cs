using System;
using System.Linq;

using Moq;
using NUnit.Framework;

using SteamGuard.TOTP.UnitTests.Utils;

namespace SteamGuard.TOTP.UnitTests
{
    public sealed class SteamGuardTests
    {
        private const string ValidTotpKey = "JBSWY3DPEHPK3PXP";
        private const string AuthenticationCodeAlphabet = "23456789BCDFGHJKMNPQRTVWXY";
        private const long FixedTimeStep = 123456789L;

        private Mock<ITimeStepProvider> timeStepProviderMock = new();
        private SteamGuard steamGuard = new(new FixedTimeStepProvider(FixedTimeStep));

        [SetUp]
        public void SetUp()
        {
            timeStepProviderMock = new Mock<ITimeStepProvider>();
            steamGuard = new SteamGuard(timeStepProviderMock.Object);
        }

        [Test]
        [TestCase("DPNAMYILQFCAOTVS32XGGV3DSX5JYSP3", 613, "D57RM")]
        [TestCase("JBSWY3DPEHPK3PXPJBSWY3DPEHPK3PXP", 1, "WD6N6")]
        [TestCase("JBSWY3DPEHPK3PXPJBSWY3DPEHPK3PXP", 3, "HKDC9")]
        [TestCase("KRSXG5DSN5XA2Z3PNVQW2YLQ", 1, "CB8F9")]
        [TestCase("KRSXG5DSN5XA2Z3PNVQW2YLQ", 54600835, "GG48P")]
        [TestCase("MZXW6YTBOJQXE2LTEQ", 3, "NCR8F")]
        [TestCase("SQUTXBT56XIDXZ63UBVVMK3ORG4ZDRCF", 873, "W28WD")]
        public void GivenSteamGuard_WhenGeneratingAnAuthenticationCode_ThenTheCorrectCodeIsReturned(string totpKey, long timeStep, string expectedCode)
        {
            timeStepProviderMock
                .Setup(provider => provider.GetCurrentTimeStep())
                .Returns(timeStep);

            Assert.That(steamGuard.GenerateAuthenticationCode(totpKey), Is.EqualTo(expectedCode));
        }

        [Test]
        public void GivenValidTotpKey_WhenGeneratingAnAuthenticationCode_ThenTheCodeHasTheExpectedLength()
            => Assert.That(
                CreateSteamGuard().GenerateAuthenticationCode(ValidTotpKey),
                Has.Length.EqualTo(5));

        [Test]
        public void GivenValidTotpKey_WhenGeneratingAnAuthenticationCode_ThenOnlySteamAlphabetCharactersAreUsed()
            => Assert.That(
                CreateSteamGuard().GenerateAuthenticationCode(ValidTotpKey).All(AuthenticationCodeAlphabet.Contains));

        [Test]
        public void GivenDifferentTimeSteps_WhenGeneratingAuthenticationCodes_ThenTheCodesDiffer()
        {
            string currentCode = CreateSteamGuard(FixedTimeStep).GenerateAuthenticationCode(ValidTotpKey);
            string nextCode = CreateSteamGuard(FixedTimeStep + 1).GenerateAuthenticationCode(ValidTotpKey);

            Assert.That(currentCode, Is.Not.EqualTo(nextCode));
        }

        [Test]
        public void GivenLowercaseTotpKey_WhenGeneratingAnAuthenticationCode_ThenTheUppercaseEquivalentIsUsed()
            => Assert.That(
                CreateSteamGuard(FixedTimeStep).GenerateAuthenticationCode(ValidTotpKey.ToLowerInvariant()),
                Is.EqualTo(CreateSteamGuard(FixedTimeStep).GenerateAuthenticationCode(ValidTotpKey)));

        [Test]
        [TestCase("")]
        [TestCase("   ")]
        public void GivenABlankTotpKey_WhenGeneratingAnAuthenticationCode_ThenAnArgumentExceptionIsThrown(string totpKey)
            => Assert.That(
                () => CreateSteamGuard().GenerateAuthenticationCode(totpKey),
                Throws.TypeOf<ArgumentException>());

        [Test]
        public void GivenANullTotpKey_WhenGeneratingAnAuthenticationCode_ThenAnArgumentNullExceptionIsThrown()
            => Assert.That(
                () => CreateSteamGuard().GenerateAuthenticationCode(null!),
                Throws.TypeOf<ArgumentNullException>());

        [Test]
        public void GivenAnInvalidTotpKey_WhenGeneratingAnAuthenticationCode_ThenABase32FormatExceptionIsThrown()
            => Assert.That(
                () => CreateSteamGuard().GenerateAuthenticationCode("NOT-BASE32!"),
                Throws.TypeOf<FormatException>());

        [Test]
        public void GivenTheDefaultConstructor_WhenGeneratingAnAuthenticationCode_ThenACodeIsReturned()
            => Assert.That(
                new SteamGuard().GenerateAuthenticationCode(ValidTotpKey),
                Has.Length.EqualTo(5));

        private static SteamGuard CreateSteamGuard()
            => CreateSteamGuard(FixedTimeStep);

        private static SteamGuard CreateSteamGuard(long timeStep)
            => new(new FixedTimeStepProvider(timeStep));
    }
}
