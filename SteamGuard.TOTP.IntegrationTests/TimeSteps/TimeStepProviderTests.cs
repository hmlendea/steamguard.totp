using System;

using NUnit.Framework;

namespace SteamGuard.TOTP.IntegrationTests.TimeSteps
{
    [TestFixture]
    public sealed class TimeStepProviderTests
    {
        private const long IntervalTicks = 30 * TimeSpan.TicksPerSecond;

        [Test]
        public void GivenTheDefaultProvider_WhenReadingTheCurrentTimeStep_ThenItIsNonNegative()
            => Assert.That(
                new TimeStepProvider().GetCurrentTimeStep(),
                Is.GreaterThanOrEqualTo(0L));

        [Test]
        public void GivenTheDefaultProvider_WhenReadingTheCurrentTimeStep_ThenItIsWithinTheHalfOpenThirtySecondInterval()
        {
            long before = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30;
            long timeStep = new TimeStepProvider().GetCurrentTimeStep();
            long after = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30;

            Assert.That(timeStep, Is.InRange(before, after));
        }

        [Test]
        public void GivenTheDefaultProvider_WhenReadingTheCurrentTimeStep_ThenItMatchesTheElapsedUnixInterval()
        {
            long expected = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30;
            long timeStep = new TimeStepProvider().GetCurrentTimeStep();

            Assert.That(Math.Abs(timeStep - expected), Is.LessThanOrEqualTo(1));
        }

        [Test]
        public void GivenTheDefaultProvider_WhenReadingTheCurrentTimeStepTwice_ThenTheValueDoesNotDecrease()
        {
            long first = new TimeStepProvider().GetCurrentTimeStep();
            long second = new TimeStepProvider().GetCurrentTimeStep();

            Assert.That(second, Is.GreaterThanOrEqualTo(first));
            Assert.That(second - first, Is.LessThanOrEqualTo(1));
        }

        [Test]
        public void GivenTheDefaultProvider_WhenReadingTheCurrentTimeStepTwice_ThenItAdvancesByAtMostOneInterval()
        {
            long first = new TimeStepProvider().GetCurrentTimeStep();
            long second = new TimeStepProvider().GetCurrentTimeStep();

            Assert.That(second - first, Is.InRange(0L, 1L));
        }

        [Test]
        public void GivenTheDefaultProvider_WhenReadingTheCurrentTimeStep_ThenItIsFarBeyondTheUnixEpoch()
            => Assert.That(
                new TimeStepProvider().GetCurrentTimeStep(),
                Is.GreaterThan(10_000_000L));

        [Test]
        public void GivenTheDefaultProvider_WhenReadingTheCurrentTimeStep_ThenItRepresentsWholeThirtySecondIntervals()
            => Assert.That(
                new TimeStepProvider().GetCurrentTimeStep() * IntervalTicks,
                Is.LessThanOrEqualTo(DateTime.UtcNow.Ticks));

        [Test]
        public void GivenAFixedProviderWithZero_WhenReadingTheCurrentTimeStep_ThenZeroIsReturned()
            => Assert.That(
                new FixedTimeStepProvider(0).GetCurrentTimeStep(),
                Is.EqualTo(0L));

        [Test]
        public void GivenAFixedProviderWithAPositiveValue_WhenReadingTheCurrentTimeStep_ThenThatValueIsReturned()
            => Assert.That(
                new FixedTimeStepProvider(55752480).GetCurrentTimeStep(),
                Is.EqualTo(55752480L));

        [Test]
        public void GivenAFixedProviderWithANegativeValue_WhenReadingTheCurrentTimeStep_ThenThatValueIsReturned()
            => Assert.That(
                new FixedTimeStepProvider(-1).GetCurrentTimeStep(),
                Is.EqualTo(-1L));

        [Test]
        public void GivenAFixedProvider_WhenReadingTheCurrentTimeStepRepeatedly_ThenTheSameValueIsReturnedEveryTime()
        {
            FixedTimeStepProvider provider = new(613);

            Assert.That(provider.GetCurrentTimeStep(), Is.EqualTo(provider.GetCurrentTimeStep()));
            Assert.That(provider.GetCurrentTimeStep(), Is.EqualTo(provider.GetCurrentTimeStep()));
        }

        [Test]
        public void GivenAMockProvider_WhenReadingTheCurrentTimeStep_ThenTheConfiguredValueIsReturned()
        {
            Moq.Mock<ITimeStepProvider> mock = new();
            mock.Setup(provider => provider.GetCurrentTimeStep()).Returns(613L);

            Assert.That(mock.Object.GetCurrentTimeStep(), Is.EqualTo(613L));
            mock.Verify(provider => provider.GetCurrentTimeStep(), Moq.Times.Once);
        }
    }
}
