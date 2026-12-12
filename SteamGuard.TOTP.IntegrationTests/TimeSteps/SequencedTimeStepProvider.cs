using System.Collections.Generic;

namespace SteamGuard.TOTP.IntegrationTests.TimeSteps
{
    internal sealed class SequencedTimeStepProvider(IEnumerable<long> values) : ITimeStepProvider
    {
        private readonly Queue<long> remaining = new(values);
        private long lastValue;

        public int Calls { get; private set; }

        public long GetCurrentTimeStep()
        {
            Calls += 1;

            if (remaining.Count > 0)
            {
                lastValue = remaining.Dequeue();
            }

            return lastValue;
        }
    }
}
