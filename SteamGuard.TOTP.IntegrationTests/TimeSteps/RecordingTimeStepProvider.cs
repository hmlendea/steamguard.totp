namespace SteamGuard.TOTP.IntegrationTests.TimeSteps
{
    internal sealed class RecordingTimeStepProvider(ITimeStepProvider inner) : ITimeStepProvider
    {
        public int Calls { get; private set; }

        public long LastValue { get; private set; }

        public long GetCurrentTimeStep()
        {
            Calls += 1;
            LastValue = inner.GetCurrentTimeStep();

            return LastValue;
        }
    }
}
