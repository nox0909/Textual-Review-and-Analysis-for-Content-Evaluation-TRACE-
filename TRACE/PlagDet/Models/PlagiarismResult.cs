using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PlagDet.Models
{
    [Table("PlagiarismResults")]
    public class PlagiarismResult
    {
        [Key]
        public int ResultID { get; set; }

        [Required]
        public int DocumentID { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal SimilarityPercentage { get; set; }

        [Required]
        [StringLength(50)]
        public string Status { get; set; } = string.Empty;

        public DateTime? CheckedAt { get; set; }
    }
}