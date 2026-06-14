using System;
using System.Security.Cryptography;
using System.Text;

namespace JelosBarbershopSystem
{
    public class AdminAccount
    {
        public string Username { get; set; }
        public string PasswordHash { get; set; } // Changed from Password to PasswordHash
        public string ResetCode { get; set; }
        public bool IsLocked { get; set; }
        public int FailedAttempts { get; set; }
    }

    public static class PasswordHasher
    {
        // Create a salt for additional security
        private static string GenerateSalt()
        {
            byte[] saltBytes = new byte[16];
            using (var rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(saltBytes);
            }
            return Convert.ToBase64String(saltBytes);
        }

        // Hash password with salt using SHA256
        public static string HashPassword(string password, string salt)
        {
            using (var sha256 = SHA256.Create())
            {
                byte[] combinedBytes = Encoding.UTF8.GetBytes(password + salt);
                byte[] hashBytes = sha256.ComputeHash(combinedBytes);
                return Convert.ToBase64String(hashBytes);
            }
        }

        // Hash password with auto-generated salt (returns hash and salt)
        public static (string Hash, string Salt) HashPassword(string password)
        {
            string salt = GenerateSalt();
            string hash = HashPassword(password, salt);
            return (hash, salt);
        }

        // Verify password against stored hash and salt
        public static bool VerifyPassword(string password, string storedHash, string salt)
        {
            string computedHash = HashPassword(password, salt);
            return computedHash == storedHash;
        }
    }
}