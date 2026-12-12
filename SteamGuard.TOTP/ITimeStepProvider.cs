namespace SteamGuard.TOTP
{
    public interface ITimeStepProvider
    {
        /// <summary>
        /// Returns the current TOTP time step.
        /// </summary>
        /// <returns>The current time step.</returns>
        public long GetCurrentTimeStep();
    }
}
