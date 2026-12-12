using System;

using NuciExtensions;

namespace SteamGuard.TOTP
{
    /// <summary>
    /// Derives TOTP time steps from the system clock.
    /// </summary>
    public sealed class TimeStepProvider : ITimeStepProvider
    {
        private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

        /// <summary>
        /// Returns the current TOTP time step, counted from the Unix epoch in 30-second intervals.
        /// </summary>
        /// <returns>The current time step.</returns>
        public long GetCurrentTimeStep()
            => DateTimeExtensions.GetElapsedUnixTime(DateTime.UtcNow).Ticks / Interval.Ticks;
    }
}
