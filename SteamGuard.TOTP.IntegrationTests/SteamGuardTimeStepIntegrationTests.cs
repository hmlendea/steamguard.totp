using System;

using Moq;
using NUnit.Framework;

using SteamGuard.TOTP.IntegrationTests.TimeSteps;

namespace SteamGuard.TOTP.IntegrationTests
{
    [TestFixture]
    public sealed class SteamGuardTimeStepIntegrationTests
    {
        private const string ReferenceTotpKey = "JBSWY3DPEHPK3PXP";

        [Test]
        public void GivenAMockProvider_WhenGeneratingAnAuthenticationCode_ThenTheProviderIsQueriedExactlyOnce()
        {
            Mock<ITimeStepProvider> mock = new();
            mock.Setup(provider => provider.GetCurrentTimeStep()).Returns(613L);

            new SteamGuard(mock.Object).GenerateAuthenticationCode(ReferenceTotpKey);

            mock.Verify(provider => provider.GetCurrentTimeStep(), Times.Once);
        }

        [Test]
        public void GivenAMockProvider_WhenGeneratingAuthenticationCodesRepeatedly_ThenTheProviderIsQueriedOncePerCall()
        {
            Mock<ITimeStepProvider> mock = new();
            mock.Setup(provider => provider.GetCurrentTimeStep()).Returns(613L);
            SteamGuard steamGuard = new(mock.Object);

            for (int index = 0; index < 10; index += 1)
            {
                steamGuard.GenerateAuthenticationCode(ReferenceTotpKey);
            }

            mock.Verify(provider => provider.GetCurrentTimeStep(), Times.Exactly(10));
        }

        [Test]
        public void GivenAMockProvider_WhenGeneratingAnAuthenticationCode_ThenNoOtherMemberIsInvoked()
        {
            Mock<ITimeStepProvider> mock = new(MockBehavior.Strict);
            mock.Setup(provider => provider.GetCurrentTimeStep()).Returns(613L);

            string code = new SteamGuard(mock.Object).GenerateAuthenticationCode(ReferenceTotpKey);

            Assert.That(code, Is.EqualTo("TFJC6"));
            mock.Verify(provider => provider.GetCurrentTimeStep(), Times.Once);
            mock.VerifyNoOtherCalls();
        }

        [Test]
        public void GivenARecordingProvider_WhenGeneratingAnAuthenticationCode_ThenTheRecordedValueMatchesTheReportedCode()
        {
            RecordingTimeStepProvider recording = new(new FixedTimeStepProvider(613));
            string code = new SteamGuard(recording).GenerateAuthenticationCode(ReferenceTotpKey);

            Assert.That(recording.Calls, Is.EqualTo(1));
            Assert.That(recording.LastValue, Is.EqualTo(613L));
            Assert.That(code, Is.EqualTo("TFJC6"));
        }

        [Test]
        public void GivenASequencedProvider_WhenGeneratingTwoConsecutiveCodes_ThenEachCodeUsesItsOwnTimeStep()
        {
            SequencedTimeStepProvider sequenced = new([0, 1]);
            SteamGuard steamGuard = new(sequenced);

            string firstCode = steamGuard.GenerateAuthenticationCode(ReferenceTotpKey);
            string secondCode = steamGuard.GenerateAuthenticationCode(ReferenceTotpKey);

            Assert.That(firstCode, Is.EqualTo("VH8YJ"));
            Assert.That(secondCode, Is.EqualTo("2YXGV"));
            Assert.That(sequenced.Calls, Is.EqualTo(2));
        }

        [Test]
        public void GivenASequencedProviderThatExhaustsItsValues_WhenGeneratingFurtherCodes_ThenTheLastValueIsReused()
        {
            SequencedTimeStepProvider sequenced = new([613]);
            SteamGuard steamGuard = new(sequenced);

            string firstCode = steamGuard.GenerateAuthenticationCode(ReferenceTotpKey);
            string secondCode = steamGuard.GenerateAuthenticationCode(ReferenceTotpKey);

            Assert.That(firstCode, Is.EqualTo(secondCode));
            Assert.That(sequenced.Calls, Is.EqualTo(2));
        }

        [Test]
        public void GivenAThrowingProvider_WhenGeneratingAnAuthenticationCode_ThenTheExceptionPropagates()
            => Assert.That(
                () => new SteamGuard(new ThrowingTimeStepProvider()).GenerateAuthenticationCode(ReferenceTotpKey),
                Throws.TypeOf<InvalidTimeZoneException>());

        [Test]
        public void GivenAThrowingProvider_WhenGeneratingAnAuthenticationCode_ThenTheExceptionMessageIsPreserved()
        {
            InvalidTimeZoneException? exception = Assert.Throws<InvalidTimeZoneException>(
                () => new SteamGuard(new ThrowingTimeStepProvider()).GenerateAuthenticationCode(ReferenceTotpKey));

            Assert.That(exception!.Message, Does.Contain("time source"));
        }

        [Test]
        public void GivenAThrowingProvider_WhenGeneratingAnAuthenticationCode_ThenTheKeyHasAlreadyBeenDecoded()
        {
            SteamGuard steamGuard = new(new ThrowingTimeStepProvider());

            Assert.That(
                () => steamGuard.GenerateAuthenticationCode("JBSWY3DPEHPK3PXP!"),
                Throws.TypeOf<FormatException>());
        }

        [Test]
        public void GivenAProviderReturningZero_WhenGeneratingAnAuthenticationCode_ThenTheEpochTimeStepCodeIsReturned()
            => Assert.That(
                new SteamGuard(new FixedTimeStepProvider(0)).GenerateAuthenticationCode(ReferenceTotpKey),
                Is.EqualTo("VH8YJ"));

        [Test]
        [TestCase(0L, "VH8YJ")]
        [TestCase(29L, "X4437")]
        [TestCase(30L, "JWYGQ")]
        [TestCase(59L, "9JWF7")]
        [TestCase(60L, "KK2TT")]
        [TestCase(613L, "TFJC6")]
        public void GivenTimeStepsAtThirtySecondBoundaries_WhenGeneratingAuthenticationCodes_ThenTheReferenceCodesAreReturned(
            long timeStep,
            string expectedCode)
            => Assert.That(
                new SteamGuard(new FixedTimeStepProvider(timeStep)).GenerateAuthenticationCode(ReferenceTotpKey),
                Is.EqualTo(expectedCode));

        [Test]
        public void GivenConsecutiveTimeStepsAcrossAnIntervalBoundary_WhenGeneratingAuthenticationCodes_ThenTheCodesDiffer()
        {
            string beforeBoundary = new SteamGuard(new FixedTimeStepProvider(29)).GenerateAuthenticationCode(ReferenceTotpKey);
            string afterBoundary = new SteamGuard(new FixedTimeStepProvider(30)).GenerateAuthenticationCode(ReferenceTotpKey);

            Assert.That(beforeBoundary, Is.Not.EqualTo(afterBoundary));
        }

        [Test]
        public void GivenTheSameIntervalTimeSteps_WhenGeneratingAuthenticationCodes_ThenTheCodesAreIdenticalWithinTheWindow()
        {
            string firstSecond = new SteamGuard(new FixedTimeStepProvider(30)).GenerateAuthenticationCode(ReferenceTotpKey);
            string lastSecond = new SteamGuard(new FixedTimeStepProvider(30)).GenerateAuthenticationCode(ReferenceTotpKey);

            Assert.That(firstSecond, Is.EqualTo(lastSecond));
        }

        [Test]
        public void GivenAProviderReturningTheMaximumLongValue_WhenGeneratingAnAuthenticationCode_ThenTheCodeIsStillValid()
            => Assert.That(
                new SteamGuard(new FixedTimeStepProvider(long.MaxValue)).GenerateAuthenticationCode(ReferenceTotpKey),
                Is.EqualTo("9PYBY"));

        [Test]
        public void GivenAProviderReturningTheMinimumLongValue_WhenGeneratingAnAuthenticationCode_ThenTheCodeIsStillValid()
            => Assert.That(
                new SteamGuard(new FixedTimeStepProvider(long.MinValue)).GenerateAuthenticationCode(ReferenceTotpKey),
                Is.EqualTo("CN2RY"));

        [Test]
        public void GivenAProviderReturningANegativeTimeStep_WhenGeneratingAnAuthenticationCode_ThenTheCodeIsStillValid()
            => Assert.That(
                new SteamGuard(new FixedTimeStepProvider(-1)).GenerateAuthenticationCode(ReferenceTotpKey),
                Is.EqualTo("8P6C8"));

        [Test]
        public void GivenAProviderReturningAFixedTimeStep_WhenGeneratingAuthenticationCodesTogetherWithADefaultInstance_ThenOnlyTheFixedInstanceIsDeterministic()
        {
            SteamGuard fixedGuard = new(new FixedTimeStepProvider(613));
            SteamGuard defaultGuard = new();

            string fixedCode = fixedGuard.GenerateAuthenticationCode(ReferenceTotpKey);
            string defaultCode = defaultGuard.GenerateAuthenticationCode(ReferenceTotpKey);

            Assert.That(fixedCode, Is.EqualTo("TFJC6"));
            Assert.That(defaultCode, Has.Length.EqualTo(5));
            Assert.That(fixedGuard.GenerateAuthenticationCode(ReferenceTotpKey), Is.EqualTo(fixedCode));
        }
    }
}
