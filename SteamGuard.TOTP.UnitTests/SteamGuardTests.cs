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

        [Test]
        [TestCase("A")]
        [TestCase("AB")]
        [TestCase("ABC")]
        [TestCase("ABCD")]
        [TestCase("ABCDE")]
        [TestCase("ABCDEF")]
        [TestCase("ABCDEFG")]
        [TestCase("ABCDEFGH")]
        [TestCase("ABCDEFGH234567")]
        [TestCase("ABCDEFGH234567ABCDEFGHIJKLMNOPQRSTUVWXYZ")]
        public void GivenAValidBase32KeyOfDifferentLengths_WhenGeneratingAnAuthenticationCode_ThenAFiveCharacterCodeIsReturned(string totpKey)
            => Assert.That(
                CreateSteamGuard().GenerateAuthenticationCode(totpKey),
                Has.Length.EqualTo(5));

        [Test]
        [TestCase("ABCDEFGHIJKLMNOPQRSTUVWXYZ234567")]
        [TestCase("abcdefghijklmnopqrstuvwxyz234567")]
        [TestCase("ABCDEFGHIJKLMNOPQRSTUVWXYZ234567ABCDEFGHIJKLMNOPQRSTUVWXYZ234567")]
        public void GivenAKeyContainingEveryBase32Letter_WhenGeneratingAnAuthenticationCode_ThenOnlyAuthenticationAlphabetCharactersAreReturned(string totpKey)
            => Assert.That(
                CreateSteamGuard().GenerateAuthenticationCode(totpKey).All(AuthenticationCodeAlphabet.Contains),
                Is.True);

        [Test]
        [TestCase(0L)]
        [TestCase(1L)]
        [TestCase(4L)]
        [TestCase(32L)]
        [TestCase(613L)]
        [TestCase(873L)]
        [TestCase(1024L)]
        [TestCase(2048L)]
        [TestCase(4096L)]
        [TestCase(8192L)]
        [TestCase(123456789L)]
        public void GivenDifferentSupportedTimeSteps_WhenGeneratingAnAuthenticationCode_ThenAValidCodeIsReturned(long timeStep)
            => Assert.That(
                CreateSteamGuard(timeStep).GenerateAuthenticationCode(ValidTotpKey),
                Does.Match("^[23456789BCDFGHJKMNPQRTVWXY]{5}$"));

        [Test]
        [TestCase(long.MinValue)]
        [TestCase(-1L)]
        [TestCase(long.MaxValue)]
        public void GivenAnExtremeTimeStep_WhenGeneratingAnAuthenticationCode_ThenAValidCodeIsReturned(long timeStep)
            => Assert.That(
                CreateSteamGuard(timeStep).GenerateAuthenticationCode(ValidTotpKey),
                Does.Match("^[23456789BCDFGHJKMNPQRTVWXY]{5}$"));

        [Test]
        public void GivenTheSameKeyAndTimeStep_WhenGeneratingAuthenticationCodesRepeatedly_ThenTheCodesRemainStable()
        {
            SteamGuard fixedSteamGuard = CreateSteamGuard(FixedTimeStep);

            string firstCode = fixedSteamGuard.GenerateAuthenticationCode(ValidTotpKey);
            string secondCode = fixedSteamGuard.GenerateAuthenticationCode(ValidTotpKey);
            string thirdCode = fixedSteamGuard.GenerateAuthenticationCode(ValidTotpKey);

            Assert.That(secondCode, Is.EqualTo(firstCode));
            Assert.That(thirdCode, Is.EqualTo(firstCode));
        }

        [Test]
        public void GivenEquivalentKeysWithDifferentLetterCase_WhenGeneratingAuthenticationCodes_ThenTheCodesMatch()
        {
            SteamGuard fixedSteamGuard = CreateSteamGuard(FixedTimeStep);

            Assert.That(
                fixedSteamGuard.GenerateAuthenticationCode(ValidTotpKey.ToUpperInvariant()),
                Is.EqualTo(fixedSteamGuard.GenerateAuthenticationCode(ValidTotpKey.ToLowerInvariant())));
        }

        [Test]
        public void GivenAConfiguredTimeStepProvider_WhenGeneratingAnAuthenticationCode_ThenTheProviderIsCalledOnce()
        {
            timeStepProviderMock
                .Setup(provider => provider.GetCurrentTimeStep())
                .Returns(FixedTimeStep);

            steamGuard.GenerateAuthenticationCode(ValidTotpKey);

            timeStepProviderMock.Verify(provider => provider.GetCurrentTimeStep(), Times.Once);
        }

        [Test]
        public void GivenAConfiguredTimeStepProvider_WhenGeneratingTwoAuthenticationCodes_ThenTheProviderIsCalledForEachCode()
        {
            timeStepProviderMock
                .Setup(provider => provider.GetCurrentTimeStep())
                .Returns(FixedTimeStep);

            steamGuard.GenerateAuthenticationCode(ValidTotpKey);
            steamGuard.GenerateAuthenticationCode(ValidTotpKey);

            timeStepProviderMock.Verify(provider => provider.GetCurrentTimeStep(), Times.Exactly(2));
        }

        [Test]
        public void GivenAnInvalidKey_WhenGeneratingAnAuthenticationCode_ThenTheTimeStepProviderIsNotCalled()
        {
            Assert.That(
                () => steamGuard.GenerateAuthenticationCode("JBSWY3DPEHPK3PXP!"),
                Throws.TypeOf<FormatException>());

            timeStepProviderMock.Verify(provider => provider.GetCurrentTimeStep(), Times.Never);
        }

        [Test]
        [TestCase(" JBSWY3DPEHPK3PXP")]
        [TestCase("JBSWY3DPEHPK3PXP ")]
        [TestCase("JBSWY3DPEHPK3PXP\n")]
        [TestCase("JBSWY3DPEHPK3PXP\t")]
        public void GivenAKeyWithWhitespace_WhenGeneratingAnAuthenticationCode_ThenAFormatExceptionIsThrown(string totpKey)
            => Assert.That(
                () => CreateSteamGuard().GenerateAuthenticationCode(totpKey),
                Throws.TypeOf<FormatException>());

        [Test]
        [TestCase("JBSWY3DPEHPK3PXP0")]
        [TestCase("JBSWY3DPEHPK3PXP1")]
        [TestCase("JBSWY3DPEHPK3PXP8")]
        [TestCase("JBSWY3DPEHPK3PXP9")]
        [TestCase("JBSWY3DPEHPK3PXP=")]
        [TestCase("JBSWY3DPEHPK3PXP-")]
        [TestCase("JBSWY3DPEHPK3PXP_")]
        public void GivenAKeyWithACharacterOutsideTheBase32Alphabet_WhenGeneratingAnAuthenticationCode_ThenAFormatExceptionIsThrown(string totpKey)
            => Assert.That(
                () => CreateSteamGuard().GenerateAuthenticationCode(totpKey),
                Throws.TypeOf<FormatException>());

        [Test]
        [TestCase("JBSWY3DPEHPK3PXP", 0L, "VH8YJ")]
        [TestCase("JBSWY3DPEHPK3PXP", 1L, "2YXGV")]
        [TestCase("JBSWY3DPEHPK3PXP", 2L, "7CMGR")]
        [TestCase("JBSWY3DPEHPK3PXP", 30L, "JWYGQ")]
        [TestCase("JBSWY3DPEHPK3PXP", 55752480L, "VWMFY")]
        [TestCase("JBSWY3DPEHPK3PXP", 123456789L, "D2VW7")]
        [TestCase("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ", 0L, "GG5F5")]
        [TestCase("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ", 1L, "PV9M4")]
        [TestCase("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ", 30L, "PW2RB")]
        public void GivenAnAdditionalKnownVector_WhenGeneratingAnAuthenticationCode_ThenTheExpectedCodeIsReturned(
            string totpKey,
            long timeStep,
            string expectedCode)
            => Assert.That(
                CreateSteamGuard(timeStep).GenerateAuthenticationCode(totpKey),
                Is.EqualTo(expectedCode));

        [Test]
        [TestCase("JBSWY3DPEHPK3PXP", "JBSWY3DPEHPK3PXQ")]
        [TestCase("JBSWY3DPEHPK3PXP", "KRSXG5DSN5XA2Z3PNVQW2YLQ")]
        [TestCase("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ", "JBSWY3DPEHPK3PXPJBSWY3DPEHPK3PXP")]
        [TestCase("MZXW6YTBOJQXE2LTEQ", "MZXW6YTBOJQXE2LTFQ")]
        public void GivenTwoDifferentKeys_WhenGeneratingAuthenticationCodesForTheSameTimeStep_ThenTheCodesDiffer(
            string firstTotpKey,
            string secondTotpKey)
        {
            SteamGuard fixedSteamGuard = CreateSteamGuard(FixedTimeStep);

            Assert.That(
                fixedSteamGuard.GenerateAuthenticationCode(firstTotpKey),
                Is.Not.EqualTo(fixedSteamGuard.GenerateAuthenticationCode(secondTotpKey)));
        }

        [Test]
        [TestCase('0')]
        [TestCase('1')]
        [TestCase('8')]
        [TestCase('9')]
        [TestCase('A')]
        [TestCase('E')]
        [TestCase('I')]
        [TestCase('L')]
        [TestCase('O')]
        [TestCase('S')]
        [TestCase('U')]
        [TestCase('Z')]
        public void GivenAValidTotpKey_WhenGeneratingAnAuthenticationCode_ThenAmbiguousCharactersAreExcluded(char ambiguousCharacter)
            => Assert.That(
                CreateSteamGuard().GenerateAuthenticationCode(ValidTotpKey),
                Does.Not.Contain(ambiguousCharacter.ToString()));

        private static SteamGuard CreateSteamGuard()
            => CreateSteamGuard(FixedTimeStep);

        private static SteamGuard CreateSteamGuard(long timeStep)
            => new(new FixedTimeStepProvider(timeStep));
    }
}
