using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace hiddenfile.Models.Entities
{
    public enum UserTier
    {
        Free,
        Premium,
        Paid
    }

    [Table("Users")]
    public class ApplicationUser
    {
        [Key]
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string UserName { get; set; }
        public string PasswordHash { get; set; }
        public UserTier Tier { get; set; } = UserTier.Free;
        public string FullName { get; set; }
        public string PhoneNumber { get; set; }
        public int? CompanyId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsBlocked { get; set; } = false;

        // Navigation
        public virtual Company Company { get; set; }
    }
}
