
namespace PlagDet.Models.ViewModels
{
    public class ScanHistoryViewModel
    {
        public List<ScanHistoryItemViewModel> History { get; set; }
            = new List<ScanHistoryItemViewModel>();
    }

    public class ScanHistoryItemViewModel
    {
        public int HistoryID { get; set; }

        public int TranslationID { get; set; }

        public int DocumentID { get; set; }

        public int ResultID { get; set; }

        public string FileName { get; set; } = string.Empty;

        public string FileType { get; set; } = string.Empty;

        public decimal SimilarityPercentage { get; set; }

        public string Status { get; set; } = string.Empty;

        public string ScanType { get; set; } = string.Empty;

        public DateTime? ScanDate { get; set; }

        public bool IsTranslation { get; set; }

        public string TargetLanguage { get; set; } = string.Empty;
    }
}
