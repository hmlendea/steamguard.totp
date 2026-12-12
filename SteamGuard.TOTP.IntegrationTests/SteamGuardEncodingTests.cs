using System;
using System.Collections.Generic;
using System.Linq;

using NUnit.Framework;

using SteamGuard.TOTP.IntegrationTests.TimeSteps;

namespace SteamGuard.TOTP.IntegrationTests
{
    [TestFixture]
    public sealed class SteamGuardEncodingTests
    {
        private const long FixedTimeStep = 613L;

        [Test]
        [TestCase("JBSWY3DPEHPK3PXP", "TFJC6")]
        [TestCase("jbswy3dpehpk3pxp", "TFJC6")]
        [TestCase("JBSWY3DPehpk3pxp", "TFJC6")]
        [TestCase("JbSwY3DpEhPk3PxP", "TFJC6")]
        [TestCase("jBsWy3DpEhPk3PxP", "TFJC6")]
        [TestCase("DPNAMYILQFCAOTVS32XGGV3DSX5JYSP3", "D57RM")]
        [TestCase("dpnamyilqfcaotvs32xggv3dsx5jysp3", "D57RM")]
        [TestCase("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ", "37F7D")]
        public void GivenATotpKeyVaryingOnlyInCase_WhenGeneratingAnAuthenticationCode_ThenTheReferenceCodeIsReturned(
            string totpKey,
            string expectedCode)
            => Assert.That(
                CreateSteamGuard().GenerateAuthenticationCode(totpKey),
                Is.EqualTo(expectedCode));

        [Test]
        public void GivenATotpKeyInEveryCaseVariant_WhenGeneratingAuthenticationCodes_ThenAllCodesAreIdentical()
        {
            string[] variants =
            [
                "JBSWY3DPEHPK3PXP",
                "jbswy3dpehpk3pxp",
                "Jbswy3dpehpk3pxp",
                "jBSWY3DPEHPK3PXP",
                "JbSwY3DpEhPk3PxP"
            ];

            string[] codes = variants
                .Select(variant => CreateSteamGuard().GenerateAuthenticationCode(variant))
                .ToArray();

            Assert.That(codes.Distinct(StringComparer.Ordinal).Count(), Is.EqualTo(1));
        }

        [Test]
        public void GivenATotpKeyWithATrailingCharacter_WhenGeneratingAnAuthenticationCode_ThenTheExtraBitsAreDiscarded()
        {
            string shorter = CreateSteamGuard().GenerateAuthenticationCode("SQUTXBT56XIDXZ63");
            string longer = CreateSteamGuard().GenerateAuthenticationCode("SQUTXBT56XIDXZ63U");

            Assert.That(shorter, Is.EqualTo(longer));
        }

        [Test]
        public void GivenTotpKeysWithTrailingCharactersAcrossManyLengths_WhenGeneratingAuthenticationCodes_ThenTheCodesPairUp()
        {
            string[] baseKeys =
            [
                "AAAAAAAA",
                "AAAAAAAAA",
                "AAAAAAAAAAAAAAAA",
                "AAAAAAAAAAAAAAAAA",
                "AAAAAAAABBBBBBBB",
                "AAAAAAAABBBBBBBBB",
                "JBSWY3DPEHPK3PXP",
                "JBSWY3DPEHPK3PXPJ"
            ];

            bool lengthIsIrrelevantWithinAWholeByte = true;

            for (int index = 0; index < baseKeys.Length; index += 2)
            {
                string shorterCode = CreateSteamGuard().GenerateAuthenticationCode(baseKeys[index]);
                string longerCode = CreateSteamGuard().GenerateAuthenticationCode(baseKeys[index + 1]);

                if (!string.Equals(shorterCode, longerCode, StringComparison.Ordinal))
                {
                    lengthIsIrrelevantWithinAWholeByte = false;
                }
            }

            Assert.That(lengthIsIrrelevantWithinAWholeByte, Is.True);
        }

        [Test]
        [TestCase("AAAAAAAA", 8)]
        [TestCase("AAAAAAAAA", 9)]
        [TestCase("AAAAAAAAAAAAAAAA", 16)]
        [TestCase("AAAAAAAAAAAAAAAAA", 17)]
        [TestCase("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA", 32)]
        [TestCase("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA", 33)]
        [TestCase("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA", 64)]
        public void GivenASingleCharacterRepeatedKey_WhenGeneratingAnAuthenticationCode_ThenFiveCharactersAreReturned(
            string totpKey,
            int length)
        {
            Assert.That(totpKey, Has.Length.EqualTo(length));
            Assert.That(
                CreateSteamGuard().GenerateAuthenticationCode(totpKey),
                Has.Length.EqualTo(5));
        }

        [Test]
        [TestCase("AAAAAAAA", "FB7MJ")]
        [TestCase("AAAAAAAAAAAAAAAA", "FB7MJ")]
        [TestCase("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA", "FB7MJ")]
        [TestCase("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA", "FB7MJ")]
        [TestCase("ZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZZ", "KQGYP")]
        [TestCase("2345672345672345", "VJGFH")]
        [TestCase("7777777777777777", "9GYCH")]
        [TestCase("ABCDEFGHIJKLMNOPQRSTUVWXYZ234567", "WNC9Q")]
        public void GivenAnAlphabetExtremeKey_WhenGeneratingAnAuthenticationCode_ThenTheReferenceCodeIsReturned(
            string totpKey,
            string expectedCode)
            => Assert.That(
                CreateSteamGuard().GenerateAuthenticationCode(totpKey),
                Is.EqualTo(expectedCode));

        [Test]
        public void GivenAKeyWithAMultiCodePointCharacter_WhenGeneratingAnAuthenticationCode_ThenAFormatExceptionIsThrown()
            => Assert.That(
                () => CreateSteamGuard().GenerateAuthenticationCode("JBSWY3DPEHPK3PXP\uD83D\uDCA5"),
                Throws.TypeOf<FormatException>());

        [Test]
        public void GivenAKeyContainingASurrogatePairAlone_WhenGeneratingAnAuthenticationCode_ThenAFormatExceptionIsThrown()
            => Assert.That(
                () => CreateSteamGuard().GenerateAuthenticationCode("\uD83D\uDCA5"),
                Throws.TypeOf<FormatException>());

        [Test]
        public void GivenTheSameKeyAndTimeStep_WhenGeneratingAuthenticationCodesRepeatedly_ThenEveryCodeIsIdentical()
        {
            HashSet<string> codes = [];

            for (int iteration = 0; iteration < 100; iteration += 1)
            {
                codes.Add(CreateSteamGuard().GenerateAuthenticationCode("JBSWY3DPEHPK3PXP"));
            }

            Assert.That(codes, Has.Count.EqualTo(1));
            Assert.That(codes.Single(), Is.EqualTo("TFJC6"));
        }

        [Test]
        public void GivenTwoSeparateInstancesWithTheSameTimeStep_WhenGeneratingAuthenticationCodes_ThenTheCodesAreIdentical()
        {
            SteamGuard first = CreateSteamGuard();
            SteamGuard second = CreateSteamGuard();

            Assert.That(
                first.GenerateAuthenticationCode("JBSWY3DPEHPK3PXP"),
                Is.EqualTo(second.GenerateAuthenticationCode("JBSWY3DPEHPK3PXP")));
        }

        private static SteamGuard CreateSteamGuard()
            => new(new FixedTimeStepProvider(FixedTimeStep));
    }
}
