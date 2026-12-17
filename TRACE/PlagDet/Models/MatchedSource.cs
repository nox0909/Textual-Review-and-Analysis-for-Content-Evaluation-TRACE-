using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PlagDet.Models
{
    [Table("MatchedSources")]
    public class MatchedSource
    {
        [Key]
        public int SourceID { get; set; }

        [Required]
        public int ResultID { get; set; }

        [Required]
        [StringLength(255)]
        public string SourceTitle { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? SourceURL { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal SimilarityPercentage { get; set; }

        public string? MatchedText { get; set; }
    }
}