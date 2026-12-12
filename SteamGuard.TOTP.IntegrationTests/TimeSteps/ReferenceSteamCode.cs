using System;
using System.Linq;
using System.Net;
using System.Security.Cryptography;

namespace SteamGuard.TOTP.IntegrationTests.TimeSteps
{
    internal static class ReferenceSteamCode
    {
        private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        private const string CodeAlphabet = "23456789BCDFGHJKMNPQRTVWXY";
        private const int CodeLength = 5;
        private const int Base32CharacterBits = 5;
        private const int ByteBits = 8;
        private const int OffsetIndex = 19;
        private const int OffsetMask = 0x0F;
        private const int TruncationMask = 0x7F;
        private const int ByteMask = 0xFF;
        private const int ByteShift = 8;
        private const int HalfWordShift = 16;
        private const int WordShift = 24;

        internal static string Generate(string totpKey, long timeStep)
        {
            byte[] key = DecodeBase32(totpKey);
            byte[] timeStepBytes = BitConverter.GetBytes(IPAddress.HostToNetworkOrder(timeStep));
            byte[] digest = HMACSHA1.HashData(key, timeStepBytes);

            return MapBinaryCode(Truncate(digest));
        }

        private static int Truncate(byte[] digest)
        {
            int offset = digest[OffsetIndex] & OffsetMask;

            return
                ((digest[offset] & TruncationMask) << WordShift) |
                ((digest[offset + 1] & ByteMask) << HalfWordShift) |
                ((digest[offset + 2] & ByteMask) << ByteShift) |
                (digest[offset + 3] & ByteMask);
        }

        private static string MapBinaryCode(int binaryCode)
        {
            char[] characters = new char[CodeLength];

            for (int index = 0; index < CodeLength; index += 1)
            {
                characters[index] = CodeAlphabet[binaryCode % CodeAlphabet.Length];
                binaryCode /= CodeAlphabet.Length;
            }

            return new string(characters);
        }

        private static byte[] DecodeBase32(string source)
        {
            string bits = string.Concat(
                source
                    .ToUpperInvariant()
                    .Select(character => Convert.ToString(Base32Alphabet.IndexOf(character), 2).PadLeft(Base32CharacterBits, '0')));

            byte[] bytes = new byte[bits.Length / ByteBits];

            for (int index = 0; index < bytes.Length; index += 1)
            {
                bytes[index] = Convert.ToByte(bits.Substring(index * ByteBits, ByteBits), 2);
            }

            return bytes;
        }
    }
}
