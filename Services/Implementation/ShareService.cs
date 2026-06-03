using hiddenfile.Data;
using hiddenfile.Models.Entities;
using hiddenfile.Services.Interfaces;
using System;
using System.Data.Entity;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace hiddenfile.Services.Implementation
{
    public class ShareService : IShareService
    {
        private readonly AppDbContext _db;
        private readonly IFileService _fileService;

        public ShareService(AppDbContext db, IFileService fileService = null)
        {
            _db = db;
            _fileService = fileService ?? new FileService();
        }

        public async Task<Share> CreateShareAsync(ShareType type, ApplicationUser user, string pin = null, int? expiryHours = null, int? maxAccess = null)
        {
            var share = new Share
            {
                Id = Guid.NewGuid(),
                Token = GenerateToken(),
                Type = type,
                CreatedAt = DateTime.UtcNow
            };

            if (user == null)
            {
                // Anonymous: fixed 12h, 1-time use, no email
                share.UserId = null;
                share.ExpiresAt = DateTime.UtcNow.AddHours(12);
                share.AccessLimit = 1;
                share.AllowEmailOption = false;
                share.IsPaidShare = false;
            }
            else if (user.Tier == UserTier.Free || user.Tier == UserTier.Premium)
            {
                // Registered: default 24h customizable, email allowed
                share.UserId = user.Id;
                share.ExpiresAt = DateTime.UtcNow.AddHours(expiryHours ?? 24);
                share.AccessLimit = maxAccess ?? 1; // default to 1-time use
                share.AllowEmailOption = true;
                share.IsPaidShare = false;
            }
            else if (user.Tier == UserTier.Paid)
            {
                share.UserId = user.Id;
                share.ExpiresAt = DateTime.UtcNow.AddHours(expiryHours ?? 24);
                share.AccessLimit = maxAccess ?? 1;
                share.AllowEmailOption = true;
                share.IsPaidShare = true;
            }

            // Hash the PIN if provided
            if (!string.IsNullOrEmpty(pin))
            {
                share.PINHash = HashPIN(pin);
            }

            _db.Shares.Add(share);
            await _db.SaveChangesAsync();
            return share;
        }

        public async Task<Share> GetValidShareByTokenAsync(string token)
        {
            var share = await _db.Shares
                .Include(s => s.Files)
                .Include(s => s.TextContent)
                .FirstOrDefaultAsync(s => s.Token == token && !s.IsRevoked);

            if (share == null) return null;

            // Check expiration
            if (share.ExpiresAt.HasValue && share.ExpiresAt.Value < DateTime.UtcNow)
            {
                share.IsRevoked = true;
                foreach (var file in share.Files)
                {
                    _fileService.DeleteFile(file.StoragePath);
                }
                await _db.SaveChangesAsync();
                return null;
            }

            // Check access limit
            if (share.AccessLimit.HasValue && share.AccessCount >= share.AccessLimit.Value)
            {
                share.IsRevoked = true;
                foreach (var file in share.Files)
                {
                    _fileService.DeleteFile(file.StoragePath);
                }
                await _db.SaveChangesAsync();
                return null;
            }

            return share;
        }

        public async Task<bool> RecordAccessAsync(Guid shareId)
        {
            var share = await _db.Shares.FindAsync(shareId);
            if (share == null || share.IsRevoked) return false;

            share.AccessCount++;

            // Self-destruct if limit reached
            if (share.AccessLimit.HasValue && share.AccessCount >= share.AccessLimit.Value)
            {
                share.IsRevoked = true;
                
                // Ensure the Files collection is loaded from the database
                await _db.Entry(share).Collection(s => s.Files).LoadAsync();
                
                var filesToDelete = share.Files?.Select(f => f.StoragePath).ToList() ?? new System.Collections.Generic.List<string>();
                if (filesToDelete.Any())
                {
                    System.Web.Hosting.HostingEnvironment.QueueBackgroundWorkItem(async ct => 
                    {
                        try
                        {
                            // Wait 5 minutes to give the user time to complete the downloads
                            await Task.Delay(TimeSpan.FromMinutes(5), ct);
                            var fileService = new FileService();
                            foreach (var path in filesToDelete)
                            {
                                fileService.DeleteFile(path);
                            }
                        }
                        catch { /* Ignore background errors */ }
                    });
                }
            }

            await _db.SaveChangesAsync();
            return true;
        }

        public bool VerifyPIN(Share share, string pin)
        {
            if (string.IsNullOrEmpty(share.PINHash)) return true; // No PIN set
            return share.PINHash == HashPIN(pin);
        }

        public async Task RevokeShareAsync(Guid shareId)
        {
            var share = await _db.Shares.Include("Files").FirstOrDefaultAsync(s => s.Id == shareId);
            if (share != null)
            {
                share.IsRevoked = true;
                
                // Physically delete files from source
                foreach (var file in share.Files)
                {
                    _fileService.DeleteFile(file.StoragePath);
                }

                await _db.SaveChangesAsync();
            }
        }

        private string GenerateToken()
        {
            var bytes = new byte[16];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }
            return Convert.ToBase64String(bytes)
                .Replace("+", "")
                .Replace("/", "")
                .Replace("=", "")
                .Substring(0, 16);
        }

        private string HashPIN(string pin)
        {
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(pin));
                return Convert.ToBase64String(bytes);
            }
        }

        public async Task<int> CleanupExpiredSharesAsync(int batchSize = 50)
        {
            var expiredShares = await _db.Shares
                .Where(s => !s.IsRevoked && s.ExpiresAt.HasValue && s.ExpiresAt.Value < DateTime.UtcNow)
                .OrderBy(s => s.ExpiresAt)
                .Take(batchSize)
                .Select(s => new { s.Id })
                .ToListAsync();

            if (!expiredShares.Any())
            {
                return 0;
            }

            var shareIds = expiredShares.Select(s => s.Id).ToList();

            var filesToDelete = await _db.SharedFiles
                .Where(f => shareIds.Contains(f.ShareId))
                .Select(f => f.StoragePath)
                .ToListAsync();

            var sharesToExpire = await _db.Shares
                .Where(s => shareIds.Contains(s.Id))
                .ToListAsync();

            foreach (var share in sharesToExpire)
            {
                share.IsRevoked = true;
            }

            if (sharesToExpire.Any())
            {
                await _db.SaveChangesAsync();
            }

            foreach (var path in filesToDelete)
            {
                _fileService.DeleteFile(path);
            }

            return sharesToExpire.Count;
        }
    }
}
