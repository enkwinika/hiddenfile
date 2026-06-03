using System;
using System.Security.Cryptography;
using System.Text;

namespace hiddenfile.App_Start
{
    public static class SecureAdminCredentials
    {
        private const string AdminUsername = "enkw";
        private const string AdminPasswordHash = "71p38RbUq0CdDHnCBHaPm67wBwnhWazcrQXfEVtCvVY="; // SHA256 hash of admin with salt
        private const string Salt = "HiddenFileAdminSalt2024";

        public static bool VerifyAdminCredentials(string username, string password)
        {
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
                return false;

            if (username != AdminUsername)
                return false;

            return VerifyPassword(password);
        }

        private static bool VerifyPassword(string plainTextPassword)
        {
            try
            {
                string hash = HashPassword(plainTextPassword);
                return hash == AdminPasswordHash;
            }
            catch
            {
                return false;
            }
        }

        private static string HashPassword(string password)
        {
            using (var sha = SHA256.Create())
            {
                string combined = password + Salt;
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(combined));
                return Convert.ToBase64String(bytes);
            }
        }
    }
}
