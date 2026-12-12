using System;
using System.Collections.Generic;

using NUnit.Framework;

using SteamGuard.TOTP.IntegrationTests.TimeSteps;

namespace SteamGuard.TOTP.IntegrationTests
{
    [TestFixture]
    public sealed class TimeStepSequenceTests
    {
        private const string ReferenceTotpKey = "JBSWY3DPEHPK3PXP";

        [Test]
        public void GivenASequencedProviderWithThreeValues_WhenConsumingThem_ThenTheyAreReturnedInOrder()
        {
            SequencedTimeStepProvider provider = new([10, 20, 30]);

            Assert.That(provider.GetCurrentTimeStep(), Is.EqualTo(10L));
            Assert.That(provider.GetCurrentTimeStep(), Is.EqualTo(20L));
            Assert.That(provider.GetCurrentTimeStep(), Is.EqualTo(30L));
            Assert.That(provider.Calls, Is.EqualTo(3));
        }

        [Test]
        public void GivenASequencedProvider_WhenExhausted_ThenItRepeatsTheFinalValue()
        {
            SequencedTimeStepProvider provider = new([613]);

            provider.GetCurrentTimeStep();

            Assert.That(provider.GetCurrentTimeStep(), Is.EqualTo(613L));
            Assert.That(provider.GetCurrentTimeStep(), Is.EqualTo(613L));
        }

        [Test]
        public void GivenAnEmptySequencedProvider_WhenConsumed_ThenZeroIsReturned()
        {
            SequencedTimeStepProvider provider = new([]);

            Assert.That(provider.GetCurrentTimeStep(), Is.EqualTo(0L));
            Assert.That(provider.Calls, Is.EqualTo(1));
        }

        [Test]
        public void GivenARecordingProviderWrappingAFixedProvider_WhenConsumed_ThenItRecordsEachCall()
        {
            RecordingTimeStepProvider provider = new(new FixedTimeStepProvider(613));

            provider.GetCurrentTimeStep();
            provider.GetCurrentTimeStep();
            provider.GetCurrentTimeStep();

            Assert.That(provider.Calls, Is.EqualTo(3));
            Assert.That(provider.LastValue, Is.EqualTo(613L));
        }

        [Test]
        public void GivenARecordingProviderWrappingASequence_WhenConsumedThroughSteamGuard_ThenItRecordsTheSequence()
        {
            RecordingTimeStepProvider provider = new(new SequencedTimeStepProvider([0, 1, 2]));
            SteamGuard steamGuard = new(provider);

            string first = steamGuard.GenerateAuthenticationCode(ReferenceTotpKey);
            string second = steamGuard.GenerateAuthenticationCode(ReferenceTotpKey);
            string third = steamGuard.GenerateAuthenticationCode(ReferenceTotpKey);

            Assert.That(first, Is.EqualTo("VH8YJ"));
            Assert.That(second, Is.EqualTo("2YXGV"));
            Assert.That(third, Is.EqualTo("7CMGR"));
            Assert.That(provider.Calls, Is.EqualTo(3));
        }

        [Test]
        public void GivenASequencedProvider_WhenGeneratingACodeForEachSuppliedValue_ThenEveryCodeMatchesTheReference()
        {
            long[] timeSteps = [0, 1, 30, 613, 87_391];
            SequencedTimeStepProvider provider = new(timeSteps);
            SteamGuard steamGuard = new(provider);

            foreach (long timeStep in timeSteps)
            {
                Assert.That(
                    steamGuard.GenerateAuthenticationCode(ReferenceTotpKey),
                    Is.EqualTo(ReferenceSteamCode.Generate(ReferenceTotpKey, timeStep)));
            }
        }

        [Test]
        public void GivenASequencedProviderThatContainsNegativeValues_WhenGeneratingCodes_ThenTheReferenceCodesAreReturned()
        {
            SequencedTimeStepProvider provider = new([-1L, 0L]);

            SteamGuard steamGuard = new(provider);

            Assert.That(steamGuard.GenerateAuthenticationCode(ReferenceTotpKey), Is.EqualTo("8P6C8"));
            Assert.That(steamGuard.GenerateAuthenticationCode(ReferenceTotpKey), Is.EqualTo("VH8YJ"));
        }

        [Test]
        public void GivenAThrowingProvider_WhenTheUnderlyingFailureOccurs_ThenNoCodeIsProduced()
        {
            bool codeWasProduced = false;

            try
            {
                new SteamGuard(new ThrowingTimeStepProvider()).GenerateAuthenticationCode(ReferenceTotpKey);
                codeWasProduced = true;
            }
            catch (InvalidTimeZoneException)
            {
                codeWasProduced = false;
            }

            Assert.That(codeWasProduced, Is.False);
        }

        [Test]
        public void GivenAThrowingProvider_WhenTheKeyIsInvalid_ThenTheFormatFailureIsRaisedBeforeTheClockFailure()
        {
            List<Exception> observed = [];

            try
            {
                new SteamGuard(new ThrowingTimeStepProvider()).GenerateAuthenticationCode("NOT-BASE32!");
            }
            catch (Exception exception)
            {
                observed.Add(exception);
            }

            Assert.That(observed, Has.Count.EqualTo(1));
            Assert.That(observed[0], Is.TypeOf<FormatException>());
        }

        [Test]
        public void GivenASequencedProvider_WhenItsCallCountIsInspectedAfterConstructionButBeforeUse_ThenItIsZero()
        {
            SequencedTimeStepProvider provider = new([1, 2, 3]);

            Assert.That(provider.Calls, Is.EqualTo(0));
        }

        [Test]
        public void GivenAThrowingProvider_WhenTheExceptionIsRaised_ThenItIsTheOriginalInstance()
        {
            ThrowingTimeStepProvider provider = new();

            Assert.That(
                () => provider.GetCurrentTimeStep(),
                Throws.TypeOf<InvalidTimeZoneException>().With.Message.Contain("time source"));
        }
    }
}
