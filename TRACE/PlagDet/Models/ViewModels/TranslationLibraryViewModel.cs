
namespace PlagDet.Models.ViewModels
{
    public class TranslationLibraryViewModel
    {
        public List<TranslationDocumentViewModel> Documents { get; set; }
            = new List<TranslationDocumentViewModel>();
    }

    public class TranslationDocumentViewModel
    {
        public int DocumentID { get; set; }

        public string FileName { get; set; } = string.Empty;

        public string FileType { get; set; } = string.Empty;

        public DateTime? UploadedAt { get; set; }

        public int? LatestResultID { get; set; }

        public bool HasBeenScanned => LatestResultID.HasValue;
    }
}
