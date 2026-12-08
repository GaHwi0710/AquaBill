using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace AquaBill.WinForms.Data
{
    public static class PasswordHasher
    {
        private const string SeedSaltPrefix = "AquaBill@2026:";
        public const int DefaultPbkdf2Iterations = 120000;

        private static readonly HashSet<string> WeakPasswords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "123456", "12345678", "123456789", "password", "password123",
            "admin", "admin123", "qwerty", "111111", "000000", "aquabill", "aquabill123"
        };

        public static string HashPassword(string plainPassword, int iterations = DefaultPbkdf2Iterations)
        {
            if (plainPassword == null) throw new ArgumentNullException("plainPassword");
            if (iterations < 10000) iterations = 10000;

            byte[] salt = new byte[16];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(salt);
            }

            using (Rfc2898DeriveBytes pbkdf2 = new Rfc2898DeriveBytes(plainPassword, salt, iterations, HashAlgorithmName.SHA256))
            {
                byte[] hash = pbkdf2.GetBytes(32);
                return string.Format("PBKDF2-SHA256${0}${1}${2}",
                    iterations,
                    Convert.ToBase64String(salt),
                    Convert.ToBase64String(hash));
            }
        }

        public static bool VerifyPassword(string plainPassword, string storedHash)
        {
            if (string.IsNullOrEmpty(plainPassword) || string.IsNullOrWhiteSpace(storedHash))
                return false;

            if (storedHash.StartsWith("SHA256:", StringComparison.OrdinalIgnoreCase))
            {
                string expected = ComputeSeedSha256(plainPassword);
                return FixedTimeEquals(expected, storedHash);
            }

            if (storedHash.StartsWith("PBKDF2-SHA256$", StringComparison.Ordinal))
            {
                return VerifyPbkdf2(plainPassword, storedHash, HashAlgorithmName.SHA256);
            }

            if (storedHash.StartsWith("PBKDF2$", StringComparison.Ordinal))
            {
                return VerifyPbkdf2(plainPassword, storedHash, HashAlgorithmName.SHA1);
            }

            return false;
        }

        public static bool NeedsUpgrade(string storedHash, int minimumIterations = DefaultPbkdf2Iterations)
        {
            if (string.IsNullOrWhiteSpace(storedHash)) return true;
            if (!storedHash.StartsWith("PBKDF2-SHA256$", StringComparison.Ordinal)) return true;

            string[] parts = storedHash.Split('$');
            if (parts.Length != 4) return true;
            int iterations;
            if (!int.TryParse(parts[1], out iterations)) return true;
            return iterations < minimumIterations;
        }

        public static bool ValidatePasswordStrength(string password, string username, out string errorMessage)
        {
            if (string.IsNullOrEmpty(password) || password.Length < 8)
            {
                errorMessage = "Mật khẩu phải có ít nhất 8 ký tự.";
                return false;
            }

            if (WeakPasswords.Contains(password.Trim()))
            {
                errorMessage = "Mật khẩu quá phổ biến hoặc dễ đoán. Vui lòng chọn mật khẩu mạnh hơn.";
                return false;
            }

            if (!string.IsNullOrWhiteSpace(username) &&
                password.IndexOf(username.Trim(), StringComparison.OrdinalIgnoreCase) >= 0)
            {
                errorMessage = "Mật khẩu không được chứa tên đăng nhập.";
                return false;
            }

            bool hasUpper = false;
            bool hasLower = false;
            bool hasDigit = false;
            foreach (char ch in password)
            {
                if (char.IsUpper(ch)) hasUpper = true;
                else if (char.IsLower(ch)) hasLower = true;
                else if (char.IsDigit(ch)) hasDigit = true;
            }

            if (!hasUpper || !hasLower || !hasDigit)
            {
                errorMessage = "Mật khẩu phải gồm chữ hoa, chữ thường và chữ số.";
                return false;
            }

            errorMessage = null;
            return true;
        }

        private static bool VerifyPbkdf2(string plainPassword, string storedHash, HashAlgorithmName algorithm)
        {
            string[] parts = storedHash.Split('$');
            if (parts.Length != 4) return false;

            int iterations;
            if (!int.TryParse(parts[1], out iterations) || iterations < 1000) return false;

            try
            {
                byte[] salt = Convert.FromBase64String(parts[2]);
                byte[] expected = Convert.FromBase64String(parts[3]);
                using (Rfc2898DeriveBytes pbkdf2 = new Rfc2898DeriveBytes(plainPassword, salt, iterations, algorithm))
                {
                    byte[] actual = pbkdf2.GetBytes(expected.Length);
                    return FixedTimeEquals(actual, expected);
                }
            }
            catch
            {
                return false;
            }
        }

        private static string ComputeSeedSha256(string plainPassword)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = Encoding.Unicode.GetBytes(SeedSaltPrefix + plainPassword);
                byte[] hash = sha.ComputeHash(bytes);
                StringBuilder sb = new StringBuilder("SHA256:");
                foreach (byte b in hash)
                {
                    sb.Append(b.ToString("x2"));
                }
                return sb.ToString();
            }
        }

        private static bool FixedTimeEquals(string a, string b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++)
            {
                diff |= a[i] ^ b[i];
            }
            return diff == 0;
        }

        private static bool FixedTimeEquals(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++)
            {
                diff |= a[i] ^ b[i];
            }
            return diff == 0;
        }
    }
}
