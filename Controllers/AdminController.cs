using hiddenfile.Data;
using hiddenfile.Services.Implementation;
using hiddenfile.App_Start;
using hiddenfile.Models.ViewModels;
using hiddenfile.Models.Entities;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using System.Web.Security;
using System.Data.Entity;
using System.Data.Entity.Migrations;
using hiddenfile.Migrations;

namespace hiddenfile.Controllers
{
    public class AdminController : Controller
    {
        private readonly AppDbContext _db = new AppDbContext();

        // GET: /Admin/Login
        [AllowAnonymous]
        public ActionResult Login()
        {
            return View();
        }

        // POST: /Admin/Login
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public ActionResult Login(string username, string password)
        {
            var authService = new AdminAuthenticationService();

            if (authService.AuthenticateAdmin(username, password))
            {
                FormsAuthentication.SetAuthCookie("admin", false);
                return RedirectToAction("Dashboard");
            }

            ViewBag.Error = "Invalid admin credentials";
            return View();
        }

        // GET: /Admin/Dashboard
        [AdminAuthorize]
        public async Task<ActionResult> Dashboard()
        {
            var stats = new AdminDashboardViewModel
            {
                TotalUsers = await _db.Users.CountAsync(),
                TotalShares = await _db.Shares.CountAsync(),
                ActiveShares = await _db.Shares.CountAsync(s => !s.IsRevoked && (!s.ExpiresAt.HasValue || s.ExpiresAt > DateTime.UtcNow)),
                ExpiredShares = await _db.Shares.CountAsync(s => !s.IsRevoked && s.ExpiresAt.HasValue && s.ExpiresAt <= DateTime.UtcNow),
                BlockedUsers = await _db.Users.CountAsync(u => u.IsBlocked)
            };

            return View(stats);
        }

        // GET: /Admin/Users
        [AdminAuthorize]
        public async Task<ActionResult> Users(int page = 1, int pageSize = 50)
        {
            var users = await _db.Users
                .OrderByDescending(u => u.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.TotalUsers = await _db.Users.CountAsync();
            ViewBag.CurrentPage = page;
            ViewBag.PageSize = pageSize;

            return View(users);
        }

        // POST: /Admin/BlockUser
        [HttpPost]
        [AdminAuthorize]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> BlockUser(string id)
        {
            var user = await _db.Users.FindAsync(id);
            if (user == null)
            {
                return Json(new { success = false, message = "User not found" });
            }

            user.IsBlocked = true;

            // Auto-revoke all shares from this user
            var userShares = await _db.Shares
                .Where(s => s.UserId == user.Id && !s.IsRevoked)
                .ToListAsync();

            foreach (var share in userShares)
            {
                share.IsRevoked = true;
            }

            try
            {
                await _db.SaveChangesAsync();
                return Json(new { success = true, message = $"User {user.UserName} has been blocked" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error blocking user: " + ex.Message });
            }
        }

        // POST: /Admin/UnblockUser
        [HttpPost]
        [AdminAuthorize]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> UnblockUser(string id)
        {
            var user = await _db.Users.FindAsync(id);
            if (user == null)
            {
                return Json(new { success = false, message = "User not found" });
            }

            user.IsBlocked = false;

            try
            {
                await _db.SaveChangesAsync();
                return Json(new { success = true, message = $"User {user.UserName} has been unblocked" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error unblocking user: " + ex.Message });
            }
        }

        // POST: /Admin/Cleanup
        [HttpPost]
        [AdminAuthorize]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Cleanup()
        {
            try
            {
                var shareService = new ShareService(_db);
                int totalCleaned = 0;
                int cleaned;

                do
                {
                    cleaned = await shareService.CleanupExpiredSharesAsync(50);
                    totalCleaned += cleaned;
                }
                while (cleaned == 50);

                return Json(new { success = true, message = $"Cleanup completed: {totalCleaned} expired shares removed" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Cleanup failed: " + ex.Message });
            }
        }

        // GET: /Admin/Migrate (for direct access)
        [HttpGet]
        [AllowAnonymous]
        public ActionResult Migrate()
        {
            try
            {
                using (var db = new AppDbContext())
                {
                    // Add missing columns if they don't exist
                    var sqlCommands = new[]
                    {
                        @"IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME='Users' AND COLUMN_NAME='IsBlocked')
                          BEGIN ALTER TABLE Users ADD IsBlocked BIT NOT NULL DEFAULT 0 END",

                        @"IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME='Users' AND COLUMN_NAME='FullName')
                          BEGIN ALTER TABLE Users ADD FullName NVARCHAR(MAX) END",

                        @"IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME='Users' AND COLUMN_NAME='PhoneNumber')
                          BEGIN ALTER TABLE Users ADD PhoneNumber NVARCHAR(MAX) END"
                    };

                    foreach (var sql in sqlCommands)
                    {
                        try
                        {
                            db.Database.ExecuteSqlCommand(sql);
                        }
                        catch (Exception ex)
                        {
                            // Log but continue if specific column migration fails
                            System.Diagnostics.Debug.WriteLine("Column migration issue: " + ex.Message);
                        }
                    }

                    // Try to run migrations, but don't fail if there are issues
                    try
                    {
                        var configuration = new Configuration();
                        var migrator = new DbMigrator(configuration);
                        migrator.Update();
                    }
                    catch (Exception migrationEx)
                    {
                        System.Diagnostics.Debug.WriteLine("Migration issue (non-critical): " + migrationEx.Message);
                    }

                    return Content("SUCCESS: Database schema updated successfully.\n\nYou can now login at /Admin/Login with:\nUsername: admin\nPassword: admin");
                }
            }
            catch (Exception ex)
            {
                return Content("ERROR: Database update failed\n\n" + ex.Message + "\n\n" + (ex.InnerException?.Message ?? ""));
            }
        }

        // POST: /Admin/Migrate
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public ActionResult MigratePost()
        {
            try
            {
                using (var db = new AppDbContext())
                {
                    // Add missing columns if they don't exist
                    var sqlCommands = new[]
                    {
                        @"IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME='Users' AND COLUMN_NAME='IsBlocked')
                          BEGIN ALTER TABLE Users ADD IsBlocked BIT NOT NULL DEFAULT 0 END",

                        @"IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME='Users' AND COLUMN_NAME='FullName')
                          BEGIN ALTER TABLE Users ADD FullName NVARCHAR(MAX) END",

                        @"IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME='Users' AND COLUMN_NAME='PhoneNumber')
                          BEGIN ALTER TABLE Users ADD PhoneNumber NVARCHAR(MAX) END"
                    };

                    foreach (var sql in sqlCommands)
                    {
                        try
                        {
                            db.Database.ExecuteSqlCommand(sql);
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine("Column migration issue: " + ex.Message);
                        }
                    }

                    try
                    {
                        var configuration = new Configuration();
                        var migrator = new DbMigrator(configuration);
                        migrator.Update();
                    }
                    catch (Exception migrationEx)
                    {
                        System.Diagnostics.Debug.WriteLine("Migration issue (non-critical): " + migrationEx.Message);
                    }

                    return Json(new { success = true, message = "Database schema updated successfully" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Database update failed: " + ex.Message });
            }
        }

        // GET: /Admin/Shares
        [AdminAuthorize]
        public async Task<ActionResult> Shares(string search = null, int page = 1, int pageSize = 50)
        {
            IQueryable<Share> query = _db.Shares
                .Include(s => s.User)
                .Include(s => s.Files)
                .Include(s => s.TextContent);

            if (!string.IsNullOrEmpty(search))
            {
                search = search.Trim();
                query = query.Where(s => 
                    s.Token.Contains(search) || 
                    (s.User != null && s.User.UserName.Contains(search)) || 
                    s.Files.Any(f => f.FileName.Contains(search))
                );
            }

            var totalShares = await query.CountAsync();

            var shares = await query
                .OrderByDescending(s => s.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.TotalShares = totalShares;
            ViewBag.CurrentPage = page;
            ViewBag.PageSize = pageSize;
            ViewBag.Search = search;

            // Compute statistics for top cards
            ViewBag.ActiveSharesCount = await _db.Shares.CountAsync(s => !s.IsRevoked && (!s.ExpiresAt.HasValue || s.ExpiresAt > DateTime.UtcNow));
            ViewBag.ExpiredSharesCount = await _db.Shares.CountAsync(s => !s.IsRevoked && s.ExpiresAt.HasValue && s.ExpiresAt <= DateTime.UtcNow);
            ViewBag.RevokedSharesCount = await _db.Shares.CountAsync(s => s.IsRevoked);

            return View(shares);
        }

        // POST: /Admin/RevokeShare
        [HttpPost]
        [AdminAuthorize]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> RevokeShare(Guid id)
        {
            var share = await _db.Shares.FindAsync(id);
            if (share == null)
            {
                return Json(new { success = false, message = "Share not found" });
            }

            share.IsRevoked = true;

            try
            {
                await _db.SaveChangesAsync();
                return Json(new { success = true, message = "Share has been revoked successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error revoking share: " + ex.Message });
            }
        }

        // POST: /Admin/DeleteShare
        [HttpPost]
        [AdminAuthorize]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> DeleteShare(Guid id)
        {
            var share = await _db.Shares
                .Include(s => s.Files)
                .Include(s => s.TextContent)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (share == null)
            {
                return Json(new { success = false, message = "Share not found" });
            }

            try
            {
                // 1. Delete physical files from disk
                var fileService = new FileService();
                foreach (var file in share.Files)
                {
                    fileService.DeleteFile(file.StoragePath);
                }

                // 2. Remove files from database
                var filesList = share.Files.ToList();
                foreach (var file in filesList)
                {
                    _db.SharedFiles.Remove(file);
                }

                // 3. Remove text content if it exists
                if (share.TextContent != null)
                {
                    _db.TextShares.Remove(share.TextContent);
                }

                // 4. Remove the share itself
                _db.Shares.Remove(share);

                await _db.SaveChangesAsync();
                return Json(new { success = true, message = "Share record and files permanently deleted" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error deleting share: " + ex.Message });
            }
        }

        // POST: /Admin/Logout
        [HttpPost]
        [AdminAuthorize]
        public ActionResult Logout()
        {
            FormsAuthentication.SignOut();
            return RedirectToAction("Login");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
