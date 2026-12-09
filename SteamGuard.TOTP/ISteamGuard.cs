namespace SteamGuard.TOTP
{
    public interface ISteamGuard
    {
        /// <summary>
        /// Generates a Steam Guard authentication code from a Base32 TOTP shared secret.
        /// </summary>
        /// <param name="totpKey">The Base32-encoded TOTP shared secret.</param>
        /// <returns>The generated Steam Guard authentication code.</returns>
        public string GenerateAuthenticationCode(string totpKey);
    }
}
