using System;
using System.Security.Cryptography;

namespace DoAn_CauLong.Models
{
    public static class PasswordHash
    {
        private const int Iterations = 600000;
        private const string Prefix = "pbkdf2-sha256$600000$";

        private static byte[] Derive(string password, byte[] salt)
        {
            using (var kdf = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256))
                return kdf.GetBytes(32);
        }

        public static string Create(string password)
        {
            var salt = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
            return Prefix + Convert.ToBase64String(salt) + "$" + Convert.ToBase64String(Derive(password, salt));
        }

        public static bool Verify(string password, string stored)
        {
            if (string.IsNullOrEmpty(password) || stored == null ||
                !stored.StartsWith(Prefix, StringComparison.Ordinal)) return false;
            var parts = stored.Split('$');
            if (parts.Length != 4) return false;
            try
            {
                var salt = Convert.FromBase64String(parts[2]);
                var expected = Convert.FromBase64String(parts[3]);
                if (salt.Length != 16 || expected.Length != 32) return false;
                var actual = Derive(password, salt);
                int diff = 0;
                for (int i = 0; i < actual.Length; i++) diff |= actual[i] ^ expected[i];
                return diff == 0;
            }
            catch (FormatException) { return false; }
        }
    }
}
