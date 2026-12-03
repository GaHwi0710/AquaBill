using System;
using System.Security.Cryptography;
using System.Text;

namespace AquaBill.WinForms.Data
{
    public static class PasswordHasher
    {
        private const string SeedSaltPrefix = "AquaBill@2026:";

        public static string HashPassword(string plainPassword)
        {
            if (string.IsNullOrEmpty(plainPassword))
            {
                throw new ArgumentException("Mật khẩu không được để trống.");
            }

            byte[] salt = new byte[16];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(salt);
            }

            const int iterations = 10000;
            using (Rfc2898DeriveBytes pbkdf2 = new Rfc2898DeriveBytes(plainPassword, salt, iterations))
            {
                byte[] hash = pbkdf2.GetBytes(32);
                return string.Format("PBKDF2${0}${1}${2}",
                    iterations,
                    Convert.ToBase64String(salt),
                    Convert.ToBase64String(hash));
            }
        }

        public static bool VerifyPassword(string plainPassword, string storedHash)
        {
            if (string.IsNullOrEmpty(plainPassword) || string.IsNullOrEmpty(storedHash))
            {
                return false;
            }

            if (storedHash.StartsWith("SHA256:", StringComparison.OrdinalIgnoreCase))
            {
                string expectedHex = storedHash.Substring("SHA256:".Length).Trim().ToLowerInvariant();
                string actualHex = ComputeSha256Hex(SeedSaltPrefix + plainPassword);
                return SlowEquals(Encoding.ASCII.GetBytes(expectedHex), Encoding.ASCII.GetBytes(actualHex));
            }

            if (storedHash.StartsWith("PBKDF2$", StringComparison.Ordinal))
            {
                string[] parts = storedHash.Split('$');
                if (parts.Length != 4) return false;
                int iterations;
                if (!int.TryParse(parts[1], out iterations) || iterations <= 0 || iterations > 1000000) return false;

                try
                {
                    byte[] salt = Convert.FromBase64String(parts[2]);
                    byte[] expected = Convert.FromBase64String(parts[3]);
                    if (salt.Length == 0 || expected.Length == 0) return false;
                    using (Rfc2898DeriveBytes pbkdf2 = new Rfc2898DeriveBytes(plainPassword, salt, iterations))
                    {
                        byte[] actual = pbkdf2.GetBytes(expected.Length);
                        return SlowEquals(expected, actual);
                    }
                }
                catch (FormatException)
                {
                    return false;
                }
                catch (ArgumentException)
                {
                    return false;
                }
            }

            return false;
        }

        private static string ComputeSha256Hex(string input)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = Encoding.Unicode.GetBytes(input);
                byte[] digest = sha.ComputeHash(bytes);
                StringBuilder sb = new StringBuilder(digest.Length * 2);
                for (int i = 0; i < digest.Length; i++)
                {
                    sb.Append(digest[i].ToString("x2"));
                }
                return sb.ToString();
            }
        }

        private static bool SlowEquals(byte[] a, byte[] b)
        {
            uint diff = (uint)a.Length ^ (uint)b.Length;
            for (int i = 0; i < a.Length && i < b.Length; i++)
            {
                diff |= (uint)(a[i] ^ b[i]);
            }
            return diff == 0;
        }
    }
}
