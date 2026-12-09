using System;
using System.Linq;
using System.Net;
using System.Security.Cryptography;

namespace SteamGuard.TOTP
{
    /// <summary>
    /// Generates Steam Guard authentication codes from Base32-encoded TOTP shared secrets.
    /// </summary>
    /// <param name="timeStepProvider">The provider of the current TOTP time step.</param>
    public sealed class SteamGuard(ITimeStepProvider timeStepProvider) : ISteamGuard
    {
        private const int CodeLength = 5;
        private const int Base32CharacterBits = 5;
        private const int ByteBits = 8;
        private const int HmacOffsetIndex = 19;
        private const int HmacOffsetMask = 0x0F;
        private const int TruncationMask = 0x7F;
        private const int ByteMask = 0xFF;
        private const int ByteShift = 8;
        private const int HalfWordShift = 16;
        private const int WordShift = 24;
        private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        private const string AuthenticationCodeAlphabet = "23456789BCDFGHJKMNPQRTVWXY";

        /// <summary>
        /// Initialises a new instance that derives the time step from the system clock.
        /// </summary>
        public SteamGuard()
            : this(new TimeStepProvider())
        {
        }

        /// <summary>
        /// Generates a Steam Guard authentication code from a Base32-encoded TOTP shared secret.
        /// </summary>
        /// <param name="totpKey">The Base32-encoded TOTP shared secret.</param>
        /// <returns>The generated Steam Guard authentication code.</returns>
        /// <exception cref="ArgumentNullException">The TOTP key is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">The TOTP key is empty or composed entirely of whitespace.</exception>
        /// <exception cref="FormatException">The TOTP key contains a character outside the Base32 alphabet.</exception>
        public string GenerateAuthenticationCode(string totpKey)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(totpKey);

            byte[] securityToken = EncodeToBase32(totpKey);
            using HMACSHA1 algorithm = new(securityToken);
            int binCode = ComputeTotp(algorithm);

            return GenerateCodeFromBinCode(binCode);
        }

        private int ComputeTotp(HashAlgorithm algorithm)
        {
            long currentTimeStep = timeStepProvider.GetCurrentTimeStep();
            byte[] timeStepBytes = BitConverter.GetBytes(IPAddress.HostToNetworkOrder(currentTimeStep));
            byte[] hmac = algorithm.ComputeHash(timeStepBytes);
            int offset = hmac[HmacOffsetIndex] & HmacOffsetMask;

            return
                ((hmac[offset] & TruncationMask) << WordShift) |
                ((hmac[offset + 1] & ByteMask) << HalfWordShift) |
                ((hmac[offset + 2] & ByteMask) << ByteShift) |
                (hmac[offset + 3] & ByteMask);
        }

        private static string GenerateCodeFromBinCode(int binCode)
        {
            char[] code = new char[CodeLength];

            for (int index = 0; index < CodeLength; index += 1)
            {
                code[index] = AuthenticationCodeAlphabet[binCode % AuthenticationCodeAlphabet.Length];
                binCode /= AuthenticationCodeAlphabet.Length;
            }

            return new string(code);
        }

        private static byte[] EncodeToBase32(string source)
        {
            string bits = string.Concat(
                source
                    .ToUpperInvariant()
                    .Select(character => Convert.ToString(GetBase32Value(character), 2).PadLeft(Base32CharacterBits, '0')));

            byte[] bytes = new byte[bits.Length / ByteBits];

            for (int index = 0; index < bytes.Length; index += 1)
            {
                bytes[index] = Convert.ToByte(bits.Substring(index * ByteBits, ByteBits), 2);
            }

            return bytes;
        }

        private static int GetBase32Value(char character)
        {
            int value = Base32Alphabet.IndexOf(character);

            if (value < 0)
            {
                throw new FormatException("The TOTP key contains a character outside the Base32 alphabet.");
            }

            return value;
        }
    }
}
