using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace hiddenfile.Models.Entities
{
    public class TextShare
    {
        [Key, ForeignKey("Share")]
        public Guid ShareId { get; set; }

        public string EncryptedContent { get; set; }

        public virtual Share Share { get; set; }
    }
}
