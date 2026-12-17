
namespace PlagDet.Models.ViewModels
{
    public class DocumentPreviewViewModel
    {
        public int DocumentID { get; set; }

        public string FileName { get; set; } = string.Empty;

        public string FileType { get; set; } = string.Empty;

        public DateTime? UploadedAt { get; set; }

        public string PreviewContent { get; set; } = string.Empty;

        public bool IsPdf { get; set; }
    }
}
