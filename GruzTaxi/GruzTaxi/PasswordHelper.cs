using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace GruzTaxi
{
    public static class PasswordHelper
    {
        public static string Hash(string password)
        {
            byte[] salt = new byte[16];
            using (var rng = RandomNumberGenerator.Create())
                rng.GetBytes(salt);

            string hash = ComputeHash(salt, password);
            return ToHex(salt) + ":" + hash;
        }

        public static bool Verify(string password, string stored)
        {
            if (string.IsNullOrWhiteSpace(stored) || !stored.Contains(":"))
                return false;

            var parts = stored.Split(':');
            if (parts.Length != 2) return false;

            byte[] salt = FromHex(parts[0]);
            string expected = parts[1];
            string actual = ComputeHash(salt, password);
            return SlowEquals(expected, actual);
        }

        private static string ComputeHash(byte[] salt, string password)
        {
            using (var sha = SHA256.Create())
            {
                byte[] pwd = Encoding.UTF8.GetBytes(password);
                byte[] combined = new byte[salt.Length + pwd.Length];
                Buffer.BlockCopy(salt, 0, combined, 0, salt.Length);
                Buffer.BlockCopy(pwd, 0, combined, salt.Length, pwd.Length);
                return ToHex(sha.ComputeHash(combined));
            }
        }

        private static string ToHex(byte[] bytes) =>
            BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();

        private static byte[] FromHex(string hex) =>
            Enumerable.Range(0, hex.Length / 2)
                      .Select(i => Convert.ToByte(hex.Substring(i * 2, 2), 16))
                      .ToArray();

        private static bool SlowEquals(string a, string b)
        {
            if (a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }
    }
}