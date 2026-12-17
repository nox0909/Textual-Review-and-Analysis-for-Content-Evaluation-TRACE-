using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PlagDet.Models
{
    [Table("Documents")]
    public class Document
    {
        [Key]
        public int DocumentID { get; set; }

        [Required]
        public int UserID { get; set; }

        [Required]
        [StringLength(255)]
        public string FileName { get; set; } = string.Empty;

        [Required]
        [StringLength(500)]
        public string FilePath { get; set; } = string.Empty;

        [StringLength(50)]
        public string? FileType { get; set; }

        public DateTime? UploadedAt { get; set; }
    }
}