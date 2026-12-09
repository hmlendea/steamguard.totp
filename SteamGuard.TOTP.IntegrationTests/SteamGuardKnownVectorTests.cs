using NUnit.Framework;

using SteamGuard.TOTP.IntegrationTests.TimeSteps;

namespace SteamGuard.TOTP.IntegrationTests
{
    [TestFixture]
    public sealed class SteamGuardKnownVectorTests
    {
        [TestCase("JBSWY3DPEHPK3PXP", 0L, "VH8YJ")]
        [TestCase("JBSWY3DPEHPK3PXP", 1L, "2YXGV")]
        [TestCase("JBSWY3DPEHPK3PXP", 2L, "7CMGR")]
        [TestCase("JBSWY3DPEHPK3PXP", 30L, "JWYGQ")]
        [TestCase("JBSWY3DPEHPK3PXP", 613L, "TFJC6")]
        [TestCase("JBSWY3DPEHPK3PXP", 55752480L, "VWMFY")]
        [TestCase("JBSWY3DPEHPK3PXP", 123456789L, "D2VW7")]
        [TestCase("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ", 0L, "GG5F5")]
        [TestCase("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ", 1L, "PV9M4")]
        [TestCase("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ", 2L, "B26KJ")]
        [TestCase("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ", 30L, "PW2RB")]
        [TestCase("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ", 55752480L, "YJWRC")]
        [TestCase("DPNAMYILQFCAOTVS32XGGV3DSX5JYSP3", 613L, "D57RM")]
        [TestCase("KRSXG5DSN5XA2Z3PNVQW2YLQ", 54600835L, "GG48P")]
        [TestCase("MZXW6YTBOJQXE2LTEQ", 3L, "NCR8F")]
        [TestCase("SQUTXBT56XIDXZ63UBVVMK3ORG4ZDRCF", 873L, "W28WD")]
        public void GivenAKnownVector_WhenGeneratingAnAuthenticationCode_ThenTheReferenceCodeIsReturned(
            string totpKey,
            long timeStep,
            string expectedCode)
            => Assert.That(
                CreateSteamGuard(timeStep).GenerateAuthenticationCode(totpKey),
                Is.EqualTo(expectedCode));

        private static SteamGuard CreateSteamGuard(long timeStep)
            => new(new FixedTimeStepProvider(timeStep));
    }
}
