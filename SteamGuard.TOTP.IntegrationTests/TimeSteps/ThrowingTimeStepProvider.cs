using System;

namespace SteamGuard.TOTP.IntegrationTests.TimeSteps
{
    internal sealed class ThrowingTimeStepProvider : ITimeStepProvider
    {
        public long GetCurrentTimeStep()
            => throw new InvalidTimeZoneException("The time source is unavailable.");
    }
}
