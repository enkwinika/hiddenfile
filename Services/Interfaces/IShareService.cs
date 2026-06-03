using System;
using hiddenfile.Models.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace hiddenfile.Services.Interfaces
{
    public interface IShareService
    {
        /// <summary>
        /// Creates a new share record with tiered logic.
        /// </summary>
        Task<Share> CreateShareAsync(ShareType type, ApplicationUser user, string pin = null, int? expiryHours = null, int? maxAccess = null);

        /// <summary>
        /// Validates a token and returns the share if valid.
        /// </summary>
        Task<Share> GetValidShareByTokenAsync(string token);

        /// <summary>
        /// Increments access count and handles self-destruction.
        /// </summary>
        Task<bool> RecordAccessAsync(Guid shareId);

        /// <summary>
        /// Checks if a PIN is valid for a share.
        /// </summary>
        bool VerifyPIN(Share share, string pin);

        /// <summary>
        /// Revokes a share manually.
        /// </summary>
        Task RevokeShareAsync(Guid shareId);

        /// <summary>
        /// Cleans up any expired shares that have not yet been revoked.
        /// </summary>
        Task<int> CleanupExpiredSharesAsync(int batchSize = 50);
    }
}
