using System;
using System.Collections.Generic;

namespace hiddenfile.Models.ViewModels
{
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
        public DateTime CreatedAt { get; set; }
        public int ShareCount { get; set; }
    }

    public class AdminLoginViewModel
    {
        public string Username { get; set; }
        public string Password { get; set; }
    }
}
