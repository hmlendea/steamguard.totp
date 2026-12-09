using System.Globalization;
using System.Linq;

using NUnit.Framework;

using SteamGuard.TOTP.IntegrationTests.TimeSteps;

namespace SteamGuard.TOTP.IntegrationTests
{
    [TestFixture]
    public sealed class ReferenceSteamCodeTests
    {
        [Test]
        [TestCase("JBSWY3DPEHPK3PXP", 0L, "VH8YJ")]
        [TestCase("JBSWY3DPEHPK3PXP", 1L, "2YXGV")]
        [TestCase("JBSWY3DPEHPK3PXP", 613L, "TFJC6")]
        [TestCase("JBSWY3DPEHPK3PXP", 55752480L, "VWMFY")]
        [TestCase("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ", 55752480L, "YJWRC")]
        [TestCase("DPNAMYILQFCAOTVS32XGGV3DSX5JYSP3", 613L, "D57RM")]
        [TestCase("SQUTXBT56XIDXZ63UBVVMK3ORG4ZDRCF", 873L, "W28WD")]
        [TestCase("MZXW6YTBOJQXE2LTEQ", 3L, "NCR8F")]
        public void GivenIndependentReferenceVectors_WhenComputingWithTheReferenceImplementation_ThenTheDocumentedCodeIsProduced(
            string totpKey,
            long timeStep,
            string expectedCode)
            => Assert.That(
                ReferenceSteamCode.Generate(totpKey, timeStep),
                Is.EqualTo(expectedCode));

        [Test]
        public void GivenTheReferenceImplementation_WhenComputingAcrossManyTimeSteps_ThenEveryCodeHasFiveCharacters()
        {
            string[] codes = Enumerable
                .Range(0, 2_000)
                .Select(index => ReferenceSteamCode.Generate("JBSWY3DPEHPK3PXP", index))
                .ToArray();

            Assert.That(codes.All(code => code.Length == 5), Is.True);
        }

        [Test]
        public void GivenTheReferenceImplementation_WhenVaryingOnlyTheKeyCase_ThenTheReferenceCodesAreIdentical()
        {
            string upper = ReferenceSteamCode.Generate("JBSWY3DPEHPK3PXP", 613);
            string lower = ReferenceSteamCode.Generate("jbswy3dpehpk3pxp", 613);

            Assert.That(lower, Is.EqualTo(upper));
        }

        [Test]
        public void GivenTheReferenceImplementationUnderAForeignCulture_WhenComputingACode_ThenTheCodeIsUnaffected()
        {
            CultureInfo originalCulture = CultureInfo.CurrentCulture;

            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("ar-SA");
                string arabicCode = ReferenceSteamCode.Generate("JBSWY3DPEHPK3PXP", 613);

                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                string invariantCode = ReferenceSteamCode.Generate("JBSWY3DPEHPK3PXP", 613);

                Assert.That(arabicCode, Is.EqualTo(invariantCode));
            }
            finally
            {
                CultureInfo.CurrentCulture = originalCulture;
            }
        }
    }
}
