using hiddenfile.Models.Entities;
using System.IO;
using System.Threading.Tasks;
using System.Web;

namespace hiddenfile.Services.Interfaces
{
    public interface IFileService
    {
        /// <summary>
        /// Saves and encrypts a file.
        /// </summary>
        Task<SharedFile> SaveFileAsync(HttpPostedFileBase file, ApplicationUser user);

        /// <summary>
        /// Decrypts and retrieves a file stream.
        /// </summary>
        Task<Stream> GetFileStreamAsync(SharedFile sharedFile, string password = null);

        /// <summary>
        /// Validates file against user tier limits.
        /// </summary>
        bool ValidateFile(HttpPostedFileBase file, ApplicationUser user, out string errorMessage);

        /// <summary>
        /// Deletes a physical file.
        /// </summary>
        void DeleteFile(string storagePath);
    }
}
