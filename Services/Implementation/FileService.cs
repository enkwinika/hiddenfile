using hiddenfile.Models.Entities;
using hiddenfile.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Web;
using System.Web.Hosting;
using System.Configuration;

namespace hiddenfile.Services.Implementation
{
    public class FileService : IFileService
    {
        private readonly string _uploadPath;
        private readonly byte[] _masterKey;

        public FileService()
        {
            _uploadPath = ResolveUploadPath();
            if (!Directory.Exists(_uploadPath)) Directory.CreateDirectory(_uploadPath);
            
            // In production, this should be stored securely in Web.config or Key Vault
            _masterKey = Convert.FromBase64String("A9YFzZzZzZzZzZzZzZzZzZzZzZzZzZzZzZzZzZzZzZ0="); 
        }

        private string ResolveUploadPath()
        {
            var path = HttpContext.Current?.Server.MapPath("~/Uploads/");
            if (string.IsNullOrWhiteSpace(path))
            {
                path = HostingEnvironment.MapPath("~/Uploads/");
            }

            if (string.IsNullOrWhiteSpace(path))
            {
                throw new InvalidOperationException("Could not resolve the Uploads folder path. Ensure the application is running in ASP.NET hosting context.");
            }

            return path;
        }

        public bool ValidateFile(HttpPostedFileBase file, ApplicationUser user, out string errorMessage)
        {
            errorMessage = string.Empty;
            if (file == null || file.ContentLength == 0)
            {
                errorMessage = "File is empty.";
                return false;
            }

            // Paid tier has no limits
            if (user != null && user.Tier == UserTier.Paid)
            {
                return true;
            }

            // Anonymous limits
            if (user == null)
            {
                if (file.ContentLength > 50 * 1024 * 1024)
                {
                    errorMessage = "Anonymous uploads are limited to 50MB.";
                    return false;
                }
            }

            // Format limits for Anonymous and Registered (Free/Premium)
            var extension = Path.GetExtension(file.FileName).ToLower();
            //var allowedExtensions = new[] { ".txt", ".pdf", ".jpg", ".jpeg", ".png", ".gif" };
            var allowedExtensions = new[] { ".txt", ".pdf", ".jpg", ".jpeg", ".png", ".gif", ".xls", ".doc", ".ppt", ".xlsx", ".docx", ".pptx" };

            if (!allowedExtensions.Contains(extension))
            {
                errorMessage = "File format not allowed.";
                return false;
            }

            return true;
        }

        public async Task<SharedFile> SaveFileAsync(HttpPostedFileBase file, ApplicationUser user)
        {
            var fileId = Guid.NewGuid();
            var extension = Path.GetExtension(file.FileName);
            var storageFileName = fileId.ToString() + ".enc";
            var fullPath = Path.Combine(_uploadPath, storageFileName);

            using (var aes = Aes.Create())
            {
                aes.Key = _masterKey;
                aes.GenerateIV();
                var iv = aes.IV;

                using (var fileStream = new FileStream(fullPath, FileMode.Create))
                {
                    // Write IV at the beginning of the file
                    await fileStream.WriteAsync(iv, 0, iv.Length);

                    using (var cryptoStream = new CryptoStream(fileStream, aes.CreateEncryptor(), CryptoStreamMode.Write))
                    {
                        await file.InputStream.CopyToAsync(cryptoStream);
                    }
                }

                return new SharedFile
                {
                    Id = fileId,
                    FileName = file.FileName,
                    StoragePath = storageFileName,
                    FileSize = file.ContentLength,
                    ContentType = file.ContentType
                };
            }
        }

        public async Task<Stream> GetFileStreamAsync(SharedFile sharedFile, string password = null)
        {
            var fullPath = Path.Combine(_uploadPath, sharedFile.StoragePath);
            if (!File.Exists(fullPath)) return null;

            var fileStream = new FileStream(fullPath, FileMode.Open, FileAccess.Read);
            var iv = new byte[16];
            await fileStream.ReadAsync(iv, 0, 16);

            var aes = Aes.Create();
            aes.Key = _masterKey;
            aes.IV = iv;

            var decryptor = aes.CreateDecryptor();
            return new CryptoStream(fileStream, decryptor, CryptoStreamMode.Read);
        }

        public void DeleteFile(string storagePath)
        {
            var fullPath = Path.Combine(_uploadPath, storagePath);
            if (File.Exists(fullPath)) File.Delete(fullPath);
        }
    }
}
