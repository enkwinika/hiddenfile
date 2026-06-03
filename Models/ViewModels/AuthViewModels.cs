using System.ComponentModel.DataAnnotations;

namespace hiddenfile.Models.ViewModels
{
    public class LoginViewModel
    {
        [Required]
        [Display(Name = "Username")]
        public string Username { get; set; }

        [Required]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; }

        [Display(Name = "Remember me?")]
        public bool RememberMe { get; set; }
    }

    public class RegisterViewModel
    {
        [Required]
        [Display(Name = "Username")]
        public string Username { get; set; }

        [Required]
        [StringLength(100, ErrorMessage = "The {0} must be at least {2} characters long.", MinimumLength = 6)]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; }

        [DataType(DataType.Password)]
        [Display(Name = "Confirm password")]
        [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
        public string ConfirmPassword { get; set; }
    }

    public class ProfileViewModel
    {
        [Required]
        [Display(Name = "Username (Email)")]
        public string Username { get; set; }

        [Display(Name = "Full Name")]
        public string FullName { get; set; }

        [Display(Name = "Phone Number")]
        public string PhoneNumber { get; set; }

        public string Tier { get; set; }
        public string CreatedAt { get; set; }
    }

    // Admin View Models
    public class AdminDashboardViewModel
    {
        public int TotalUsers { get; set; }
        public int TotalShares { get; set; }
        public int ActiveShares { get; set; }
        public int ExpiredShares { get; set; }
        public int BlockedUsers { get; set; }
    }

    public class AdminUserListViewModel
    {
        public string Id { get; set; }
        public string UserName { get; set; }
        public string Tier { get; set; }
        public bool IsBlocked { get; set; }
        public System.DateTime CreatedAt { get; set; }
        public int ShareCount { get; set; }
    }

    public class AdminLoginViewModel
    {
        public string Username { get; set; }
        public string Password { get; set; }
    }
}

