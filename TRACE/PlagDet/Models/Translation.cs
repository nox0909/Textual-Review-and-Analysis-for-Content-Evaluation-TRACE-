using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PlagDet.Models
{
    [Table("Translations")]
    public class Translation
    {
        [Key]
        public int TranslationID { get; set; }

        [Required]
        public int ResultID { get; set; }

        [Required]
        public string OriginalText { get; set; } = string.Empty;

        [Required]
        public string TranslatedText { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string TargetLanguage { get; set; } = string.Empty;

        public DateTime? TranslatedAt { get; set; }
    }
}