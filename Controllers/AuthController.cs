using hiddenfile.Data;
using hiddenfile.Models.Entities;
using hiddenfile.Models.ViewModels;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Hosting;
using System.Web.Mvc;
using System.Web.Security;
using System.Data.Entity;

namespace hiddenfile.Controllers
{
    [Authorize]
    public class AuthController : Controller
    {
        private readonly AppDbContext _db = new AppDbContext();
        private readonly Services.Interfaces.IShareService _shareService;

        public AuthController()
        {
            _shareService = new Services.Implementation.ShareService(_db);
        }

        [AllowAnonymous]
        public ActionResult Login(string returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<ActionResult> Login(LoginViewModel model, string returnUrl)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _db.Users.FirstOrDefaultAsync(u => u.UserName == model.Username);
            if (user != null && user.PasswordHash == model.Password) // Plain text for testing
            {
                if (user.IsBlocked)
                {
                    ModelState.AddModelError("", "Your account has been suspended.");
                    return View(model);
                }

                FormsAuthentication.SetAuthCookie(user.UserName, model.RememberMe);
                return RedirectToLocal(returnUrl);
            }

            ModelState.AddModelError("", "Invalid username or password.");
            return View(model);
        }

        [AllowAnonymous]
        public ActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<ActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                if (await _db.Users.AnyAsync(u => u.UserName == model.Username))
                {
                    ModelState.AddModelError("Username", "Username already exists.");
                    return View(model);
                }

                var user = new ApplicationUser 
                { 
                    UserName = model.Username,
                    PasswordHash = model.Password, // Plain text for testing
                    Tier = UserTier.Free,
                    CreatedAt = DateTime.UtcNow
                };

                _db.Users.Add(user);
                await _db.SaveChangesAsync();

                FormsAuthentication.SetAuthCookie(user.UserName, false);
                return RedirectToAction("Index", "Home");
            }

            return View(model);
        }

        [HttpPost]
        public async Task<ActionResult> Logout()
        {
            FormsAuthentication.SignOut();
            return RedirectToAction("Index", "Home");
        }

        // GET: /Auth/Profile
        public new async Task<ActionResult> Profile()
        {
            var username = User.Identity.Name;
            var user = await _db.Users.FirstOrDefaultAsync(u => u.UserName == username);
            if (user == null)
            {
                return RedirectToAction("Login");
            }

            var model = new hiddenfile.Models.ViewModels.ProfileViewModel
            {
                Username = user.UserName,
                FullName = user.FullName,
                PhoneNumber = user.PhoneNumber,
                Tier = user.Tier.ToString(),
                CreatedAt = user.CreatedAt.ToString("MMMM dd, yyyy")
            };

            return View(model);
        }

        // POST: /Auth/Profile
        [HttpPost]
        [ValidateAntiForgeryToken]
        public new async Task<ActionResult> Profile(hiddenfile.Models.ViewModels.ProfileViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var currentUsername = User.Identity.Name;
            var user = await _db.Users.FirstOrDefaultAsync(u => u.UserName == currentUsername);
            if (user == null)
            {
                return RedirectToAction("Login");
            }

            // If username/email is changing, ensure it doesn't already exist
            if (model.Username != user.UserName)
            {
                if (await _db.Users.AnyAsync(u => u.UserName == model.Username))
                {
                    ModelState.AddModelError("Username", "This username/email is already taken.");
                    return View(model);
                }
                user.UserName = model.Username;
            }

            user.FullName = model.FullName;
            user.PhoneNumber = model.PhoneNumber;

            await _db.SaveChangesAsync();

            // Re-authenticate if username changed
            if (model.Username != currentUsername)
            {
                FormsAuthentication.SetAuthCookie(model.Username, false);
            }

            ViewBag.SuccessMessage = "Profile updated successfully!";
            
            // Re-fetch model fields to show latest state
            model.Tier = user.Tier.ToString();
            model.CreatedAt = user.CreatedAt.ToString("MMMM dd, yyyy");

            return View(model);
        }

        // POST: /Auth/DeleteAccount
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> DeleteAccount()
        {
            var username = User.Identity.Name;
            var user = await _db.Users.FirstOrDefaultAsync(u => u.UserName == username);
            if (user != null)
            {
                // Retrieve all shares belonging to this user
                var userShares = await _db.Shares
                    .Include(s => s.Files)
                    .Where(s => s.UserId == user.Id)
                    .ToListAsync();

                var fileService = new Services.Implementation.FileService();

                // Physically delete all their files from the disk
                foreach (var share in userShares)
                {
                    foreach (var file in share.Files)
                    {
                        try
                        {
                            fileService.DeleteFile(file.StoragePath);
                        }
                        catch { /* Ignore physical deletion errors */ }
                    }
                }

                // Explicitly remove parent Shares (which cascade-deletes SharedFiles and TextShares in DB)
                foreach (var share in userShares)
                {
                    _db.Shares.Remove(share);
                }

                // Delete the user record itself
                _db.Users.Remove(user);
                await _db.SaveChangesAsync();
            }

            // Sign out
            FormsAuthentication.SignOut();

            TempData["SuccessMessage"] = "Your account and all associated files have been permanently deleted.";
            return RedirectToAction("Index", "Home");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _db.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Helpers
        private ActionResult RedirectToLocal(string returnUrl)
        {
            if (Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("Index", "Home");
        }
        #endregion
    }
}
