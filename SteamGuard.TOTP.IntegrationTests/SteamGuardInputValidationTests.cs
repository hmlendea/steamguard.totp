using System;

using NUnit.Framework;

using SteamGuard.TOTP.IntegrationTests.TimeSteps;

namespace SteamGuard.TOTP.IntegrationTests
{
    [TestFixture]
    public sealed class SteamGuardInputValidationTests
    {
        private const long FixedTimeStep = 613L;

        [Test]
        public void GivenANullTotpKey_WhenGeneratingAnAuthenticationCode_ThenAnArgumentNullExceptionWithTheParameterNameIsThrown()
        {
            string? nullTotpKey = null;
            ArgumentNullException? exception = Assert.Throws<ArgumentNullException>(
                () => CreateSteamGuard().GenerateAuthenticationCode(nullTotpKey!));

            Assert.That(exception!.ParamName, Is.EqualTo("totpKey"));
        }

        [Test]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase("   ")]
        [TestCase("\t")]
        [TestCase("\n")]
        [TestCase("\r\n")]
        [TestCase(" \t ")]
        [TestCase("\u00A0")]
        [TestCase("\u2003")]
        public void GivenABlankTotpKey_WhenGeneratingAnAuthenticationCode_ThenAnArgumentExceptionIsThrown(string totpKey)
            => Assert.That(
                () => CreateSteamGuard().GenerateAuthenticationCode(totpKey),
                Throws.TypeOf<ArgumentException>());

        [Test]
        public void GivenABlankTotpKey_WhenGeneratingAnAuthenticationCode_ThenTheParameterNameIsReported()
        {
            ArgumentException? exception = Assert.Throws<ArgumentException>(
                () => CreateSteamGuard().GenerateAuthenticationCode("   "));

            Assert.That(exception!.ParamName, Is.EqualTo("totpKey"));
        }

        [Test]
        [TestCase("0")]
        [TestCase("1")]
        [TestCase("8")]
        [TestCase("9")]
        [TestCase("!")]
        [TestCase("-")]
        [TestCase("=")]
        [TestCase("_")]
        [TestCase("@")]
        [TestCase("#")]
        [TestCase(".")]
        [TestCase("/")]
        [TestCase("JBSWY3DPEHPK3PXP=")]
        [TestCase("=JBSWY3DPEHPK3PXP")]
        [TestCase("JBSWY3DPEHPK3PXP!")]
        [TestCase("!JBSWY3DPEHPK3PXP")]
        [TestCase("JBSWY3DP EH PK3PXP")]
        [TestCase("JBSWY3DP\tEHPK3PXP")]
        [TestCase("\u00E9")]
        [TestCase("\u00F1")]
        [TestCase("\u00D8")]
        [TestCase("\u00F8")]
        [TestCase("\u03BB")]
        [TestCase("\u0416")]
        [TestCase("\u20AC")]
        [TestCase("\uD83D\uDCA5")]
        public void GivenATotpKeyWithAnUnsupportedCharacter_WhenGeneratingAnAuthenticationCode_ThenAFormatExceptionIsThrown(string totpKey)
            => Assert.That(
                () => CreateSteamGuard().GenerateAuthenticationCode(totpKey),
                Throws.TypeOf<FormatException>());

        [Test]
        public void GivenATotpKeyWithAnUnsupportedCharacter_WhenGeneratingAnAuthenticationCode_ThenTheMessageNamesTheBase32Alphabet()
        {
            FormatException? exception = Assert.Throws<FormatException>(
                () => CreateSteamGuard().GenerateAuthenticationCode("JBSWY3DPEHPK3PXP!"));

            Assert.That(exception!.Message, Does.Contain("Base32"));
        }

        [Test]
        public void GivenATotpKeyWithAnUnsupportedCharacter_WhenGeneratingAnAuthenticationCode_ThenTheExceptionIsNotAnArgumentException()
        {
            FormatException? exception = Assert.Throws<FormatException>(
                () => CreateSteamGuard().GenerateAuthenticationCode("JBSWY3DPEHPK3PXP0"));

            Assert.That(exception, Is.Not.InstanceOf<ArgumentException>());
        }

        [Test]
        public void GivenATotpKeyWithALeadingValidPrefix_WhenGeneratingAnAuthenticationCode_ThenTheInvalidCharacterIsStillDetected()
            => Assert.That(
                () => CreateSteamGuard().GenerateAuthenticationCode("AAAAAAAA!"),
                Throws.TypeOf<FormatException>());

        [Test]
        public void GivenATotpKeyWithAMinimumLength_WhenGeneratingAnAuthenticationCode_ThenNoExceptionIsThrown()
            => Assert.That(
                CreateSteamGuard().GenerateAuthenticationCode("A"),
                Has.Length.EqualTo(5));

        private static SteamGuard CreateSteamGuard()
            => new(new FixedTimeStepProvider(FixedTimeStep));
    }
}
