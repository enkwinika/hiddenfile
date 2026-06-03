using hiddenfile.Data;
using hiddenfile.Models.Entities;
using hiddenfile.Models.ViewModels;
using hiddenfile.Services.Interfaces;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Data.Entity;

namespace hiddenfile.Controllers
{
    public class ShareController : Controller
    {
        private IFileService _fileService;
        private IShareService _shareService;

        public ShareController()
        {
            _fileService = new Services.Implementation.FileService();
            _shareService = new Services.Implementation.ShareService(new AppDbContext());
        }

        // GET: /Share/Create
        [AllowAnonymous]
        public ActionResult Create()
        {
            var user = GetCurrentUser();
            ViewBag.IsAuthenticated = Request.IsAuthenticated;
            ViewBag.UserTier = user?.Tier.ToString() ?? "Anonymous";
            ViewBag.MaxFiles = user == null ? 1 : (user.Tier == UserTier.Paid ? 50 : 5);
            return View();
        }

        // POST: /Share/Create
        [HttpPost]
        [AllowAnonymous]
        public async Task<ActionResult> Create(HttpPostedFileBase[] files, string textContent, string pin, int? expiryHours, int? maxAccess)
        {
            var user = GetCurrentUser();

            if (user != null && user.IsBlocked)
            {
                ModelState.AddModelError("", "Your account has been suspended and you cannot create shares.");
                ViewBag.IsAuthenticated = Request.IsAuthenticated;
                ViewBag.UserTier = user?.Tier.ToString() ?? "Anonymous";
                ViewBag.MaxFiles = user == null ? 1 : (user.Tier == UserTier.Paid ? 50 : 5);
                return View();
            }

            ViewBag.IsAuthenticated = Request.IsAuthenticated;
            ViewBag.UserTier = user?.Tier.ToString() ?? "Anonymous";
            ViewBag.MaxFiles = user == null ? 1 : (user.Tier == UserTier.Paid ? 50 : 5);

            var shareType = !string.IsNullOrEmpty(textContent) ? ShareType.Text : ShareType.File;

            // Enforce anonymous file count limit
            if (user == null && files != null && files.Count(f => f != null) > 1)
            {
                ModelState.AddModelError("", "Guest users can only share 1 file at a time.");
                return View();
            }

            // Enforce registered file count limit
            if (user != null && user.Tier != UserTier.Paid && files != null && files.Count(f => f != null) > 5)
            {
                ModelState.AddModelError("", "Registered users can share up to 5 files.");
                return View();
            }

            // Create the share record
            var share = await _shareService.CreateShareAsync(shareType, user, pin, expiryHours, maxAccess);

            if (shareType == ShareType.Text)
            {
                // Save encrypted text
                var db = new AppDbContext();
                var textShare = new TextShare
                {
                    ShareId = share.Id,
                    EncryptedContent = textContent // TODO: encrypt with AES
                };
                db.TextShares.Add(textShare);
                await db.SaveChangesAsync();
            }
            else if (files != null)
            {
                var db = new AppDbContext();
                foreach (var file in files.Where(f => f != null && f.ContentLength > 0))
                {
                    string error;
                    if (!_fileService.ValidateFile(file, user, out error))
                    {
                        ModelState.AddModelError("", error);
                        return View();
                    }

                    var sharedFile = await _fileService.SaveFileAsync(file, user);
                    sharedFile.ShareId = share.Id;
                    db.SharedFiles.Add(sharedFile);
                }
                await db.SaveChangesAsync();
            }

            // Build the share link
            var shareLink = Url.Action("Access", "Share", new { token = share.Token }, Request.Url.Scheme);
            
            ViewBag.ShareLink = shareLink;
            ViewBag.AllowEmail = share.AllowEmailOption;
            return View("Created");
        }

        // GET: /Share/Access/{token}
        [AllowAnonymous]
        public async Task<ActionResult> Access(string token)
        {
            var share = await _shareService.GetValidShareByTokenAsync(token);
            if (share == null)
            {
                return View("Expired");
            }

            // Check if share owner is blocked
            if (share.UserId != null)
            {
                var db = new AppDbContext();
                var owner = await db.Users.FindAsync(share.UserId);
                if (owner != null && owner.IsBlocked)
                {
                    return View("Expired");
                }
            }

            // If PIN protected, show PIN entry
            if (!string.IsNullOrEmpty(share.PINHash))
            {
                return View("PinEntry", new PinEntryViewModel { Token = token });
            }

            // Record access and show content
            await _shareService.RecordAccessAsync(share.Id);
            return View("ViewShare", share);
        }

        // POST: /Share/VerifyPin
        [HttpPost]
        [AllowAnonymous]
        public async Task<ActionResult> VerifyPin(PinEntryViewModel model)
        {
            var share = await _shareService.GetValidShareByTokenAsync(model.Token);
            if (share == null) return View("Expired");

            if (!_shareService.VerifyPIN(share, model.Pin))
            {
                ModelState.AddModelError("", "Invalid PIN.");
                return View("PinEntry", model);
            }

            await _shareService.RecordAccessAsync(share.Id);
            return View("ViewShare", share);
        }

        // GET: /Share/Download/{fileId}
        [AllowAnonymous]
        public async Task<ActionResult> Download(Guid fileId)
        {
            var db = new AppDbContext();
            var file = await db.SharedFiles.FindAsync(fileId);
            if (file == null) return HttpNotFound();

            var stream = await _fileService.GetFileStreamAsync(file);
            if (stream == null) return HttpNotFound();

            return File(stream, file.ContentType ?? "application/octet-stream", file.FileName);
        }

        // POST: /Share/SendEmail
        [HttpPost]
        public async Task<ActionResult> SendEmail(string recipientEmail, string shareLink)
        {
            var user = GetCurrentUser();
            if (user == null)
            {
                return Json(new { success = false, message = "Please login to use the email feature." });
            }

            try
            {
                var emailService = new Services.Implementation.EmailService();
                await emailService.SendShareLinkAsync(recipientEmail, shareLink, user.UserName);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error sending email: " + ex.Message });
            }
        }

        // POST: /Share/Revoke
        [HttpPost]
        [Authorize]
        public async Task<ActionResult> Revoke(Guid id)
        {
            try
            {
                await _shareService.RevokeShareAsync(id);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error revoking share: " + ex.Message });
            }
        }

        // GET: /Share/History
        [Authorize]
        public async Task<ActionResult> History()
        {
            var user = GetCurrentUser();
            if (user == null)
            {
                return RedirectToAction("Login", "Auth");
            }

            var db = new AppDbContext();
            var history = await db.Shares
                .Include("Files")
                .Where(s => s.UserId == user.Id)
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync();

            return View(history);
        }

        private ApplicationUser GetCurrentUser()
        {
            if (!Request.IsAuthenticated) return null;
            var db = new AppDbContext();
            return db.Users.FirstOrDefault(u => u.UserName == User.Identity.Name);
        }
    }
}
