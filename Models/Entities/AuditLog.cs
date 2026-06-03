using System;

namespace hiddenfile.Models.Entities
{
    public class AuditLog
    {
        public long Id { get; set; }
        public Guid? ShareId { get; set; }

        public string Action { get; set; }
        public string IPAddress { get; set; }
        public string UserAgent { get; set; }
        public string Location { get; set; }

        public DateTime Timestamp { get; set; } = DateTime.UtcNow;

        public virtual Share Share { get; set; }
    }
}
