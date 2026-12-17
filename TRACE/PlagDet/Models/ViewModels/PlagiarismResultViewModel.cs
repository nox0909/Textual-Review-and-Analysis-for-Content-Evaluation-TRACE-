namespace PlagDet.Models.ViewModels
{
    public class PlagiarismResultViewModel
    {
        public int ResultID { get; set; }

        public int DocumentID { get; set; }

        public string FileName { get; set; } = string.Empty;

        public decimal SimilarityPercentage { get; set; }

        public string Status { get; set; } = string.Empty;

        public DateTime? CheckedAt { get; set; }

        public List<MatchedSourceViewModel> MatchedSources { get; set; }
            = new List<MatchedSourceViewModel>();
    }

    public class MatchedSourceViewModel
    {
        public string SourceTitle { get; set; } = string.Empty;

        public string? SourceURL { get; set; }

        public decimal SimilarityPercentage { get; set; }
        public string? MatchedText { get; set; }
    }
}