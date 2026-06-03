using System;

namespace hiddenfile.Models.Entities
{
    public class SharedFile
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid ShareId { get; set; }

        public string FileName { get; set; }
        public string StoragePath { get; set; }
        public long FileSize { get; set; }
        public string ContentType { get; set; }

        public virtual Share Share { get; set; }
    }
}
