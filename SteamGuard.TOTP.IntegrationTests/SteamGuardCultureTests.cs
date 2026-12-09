using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

using NUnit.Framework;

using SteamGuard.TOTP.IntegrationTests.TimeSteps;

namespace SteamGuard.TOTP.IntegrationTests
{
    [TestFixture]
    public sealed class SteamGuardCultureTests
    {
        private const string ReferenceTotpKey = "JBSWY3DPEHPK3PXP";
        private const long FixedTimeStep = 613L;

        [Test]
        [TestCase("en-US")]
        [TestCase("en-GB")]
        [TestCase("ro-RO")]
        [TestCase("de-DE")]
        [TestCase("fr-FR")]
        [TestCase("tr-TR")]
        [TestCase("ar-SA")]
        [TestCase("he-IL")]
        [TestCase("fa-IR")]
        [TestCase("th-TH")]
        [TestCase("ja-JP")]
        [TestCase("zh-CN")]
        [TestCase("ru-RU")]
        [TestCase("hi-IN")]
        [TestCase("invariant")]
        public void GivenAForeignCurrentCulture_WhenGeneratingAnAuthenticationCode_ThenTheInvariantCodeIsReturned(string cultureName)
        {
            CultureInfo originalCulture = CultureInfo.CurrentCulture;
            CultureInfo originalUiCulture = CultureInfo.CurrentUICulture;

            try
            {
                CultureInfo culture = string.Equals(cultureName, "invariant", StringComparison.Ordinal)
                    ? CultureInfo.InvariantCulture
                    : new CultureInfo(cultureName);
                CultureInfo.CurrentCulture = culture;
                CultureInfo.CurrentUICulture = culture;

                Assert.That(
                    new SteamGuard(new FixedTimeStepProvider(FixedTimeStep)).GenerateAuthenticationCode(ReferenceTotpKey),
                    Is.EqualTo("TFJC6"));
            }
            finally
            {
                CultureInfo.CurrentCulture = originalCulture;
                CultureInfo.CurrentUICulture = originalUiCulture;
            }
        }

        [Test]
        public void GivenEveryAvailableCulture_WhenGeneratingAuthenticationCodes_ThenEveryCodeIsIdentical()
        {
            CultureInfo originalCulture = CultureInfo.CurrentCulture;
            HashSet<string> codes = [];

            try
            {
                foreach (CultureInfo culture in CultureInfo.GetCultures(CultureTypes.AllCultures))
                {
                    CultureInfo.CurrentCulture = culture;
                    codes.Add(new SteamGuard(new FixedTimeStepProvider(FixedTimeStep)).GenerateAuthenticationCode(ReferenceTotpKey));
                }
            }
            finally
            {
                CultureInfo.CurrentCulture = originalCulture;
            }

            Assert.That(codes, Is.EqualTo(new HashSet<string>(StringComparer.Ordinal) { "TFJC6" }));
        }

        [Test]
        public void GivenATurkishCultureAndAKeyOfOnlyAlphabeticCharacters_WhenGeneratingAnAuthenticationCode_ThenNoExceptionIsThrown()
        {
            CultureInfo originalCulture = CultureInfo.CurrentCulture;

            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("tr-TR");

                Assert.That(
                    () => new SteamGuard(new FixedTimeStepProvider(FixedTimeStep)).GenerateAuthenticationCode("AIAIAIAI"),
                    Throws.Nothing);
            }
            finally
            {
                CultureInfo.CurrentCulture = originalCulture;
            }
        }

        [Test]
        public void GivenAUnicodeNormalisationFormOfTheSameKey_WhenGeneratingAnAuthenticationCode_ThenTheResultIsUnaffected()
        {
            string composed = "JBSWY3DPEHPK3PXP";
            string decomposed = composed.Normalize(System.Text.NormalizationForm.FormD);

            Assert.That(
                new SteamGuard(new FixedTimeStepProvider(FixedTimeStep)).GenerateAuthenticationCode(decomposed),
                Is.EqualTo("TFJC6"));
        }

        [Test]
        public void GivenATurkishCultureAndALowercaseIDottedKey_WhenGeneratingAnAuthenticationCode_ThenTheInvariantUppercaseCodeIsReturned()
        {
            CultureInfo originalCulture = CultureInfo.CurrentCulture;

            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("tr-TR");

                string lowerCaseCode = new SteamGuard(new FixedTimeStepProvider(FixedTimeStep))
                    .GenerateAuthenticationCode("jbswy3dpehpk3pxp");

                Assert.That(lowerCaseCode, Is.EqualTo("TFJC6"));
            }
            finally
            {
                CultureInfo.CurrentCulture = originalCulture;
            }
        }

        [Test]
        public void GivenACultureWithAnAlternativeDigitShape_WhenGeneratingAnAuthenticationCode_ThenTheLatinReferenceCodeIsReturned()
        {
            CultureInfo originalCulture = CultureInfo.CurrentCulture;

            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("ar-EG");

                string code = new SteamGuard(new FixedTimeStepProvider(FixedTimeStep)).GenerateAuthenticationCode(ReferenceTotpKey);

                Assert.That(code, Is.EqualTo("TFJC6"));
                Assert.That(code.All(character => character <= '\u007F'), Is.True);
            }
            finally
            {
                CultureInfo.CurrentCulture = originalCulture;
            }
        }
    }
}
