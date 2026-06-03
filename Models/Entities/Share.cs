using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace hiddenfile.Models.Entities
{
    public enum ShareType
    {
        File,
        Text
    }

    public class Share
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public string UserId { get; set; } // Can be null for anonymous

        [Required]
        [StringLength(32)]
        public string Token { get; set; }

        public ShareType Type { get; set; }

        public string PINHash { get; set; }
        public string InitializationVector { get; set; }

        public DateTime? ExpiresAt { get; set; }
        public int? AccessLimit { get; set; } // Max downloads
        public int AccessCount { get; set; }

        public bool AllowEmailOption { get; set; }
        public bool IsPaidShare { get; set; }
        
        public bool IsRevoked { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation
        public virtual ApplicationUser User { get; set; }
        public virtual ICollection<SharedFile> Files { get; set; } = new List<SharedFile>();
        public virtual TextShare TextContent { get; set; }
    }
}
