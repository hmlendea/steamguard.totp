namespace SteamGuard.TOTP.IntegrationTests.TimeSteps
{
    internal sealed class FixedTimeStepProvider(long value) : ITimeStepProvider
    {
        public long GetCurrentTimeStep() => value;
    }
}
