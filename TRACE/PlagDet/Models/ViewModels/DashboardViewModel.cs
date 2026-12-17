
namespace PlagDet.Models.ViewModels
{
    public class DashboardViewModel
    {
        public int TotalDocuments { get; set; }
        public int TotalScans { get; set; }
        public int TotalTranslations { get; set; }

        public List<DashboardActivityViewModel> RecentActivities { get; set; }
            = new List<DashboardActivityViewModel>();
    }

    public class DashboardActivityViewModel
    {
        public int ResultID { get; set; }
        public int TranslationID { get; set; }

        public string FileName { get; set; } = string.Empty;
        public string FileType { get; set; } = string.Empty;
        public string ActivityType { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;

        public decimal SimilarityPercentage { get; set; }
        public DateTime? ActivityDate { get; set; }

        public bool IsTranslation { get; set; }
    }
}
