using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PlagDet.Models
{
    [Table("ScanHistory")]
    public class ScanHistory
    {
        [Key]
        public int HistoryID { get; set; }

        [Required]
        public int UserID { get; set; }

        [Required]
        public int DocumentID { get; set; }

        [Required]
        public int ResultID { get; set; }

        public DateTime? ScanDate { get; set; }
    }
}