
using Microsoft.AspNetCore.Mvc.Rendering;

namespace PlagDet.Models.ViewModels
{
    public class TranslationViewModel
    {
        public int ResultID { get; set; }

        public int DocumentID { get; set; }

        public string FileName { get; set; } = string.Empty;

        public string Mode { get; set; } = "document";

        public string TargetLanguage { get; set; } = "tl";

        public string OriginalText { get; set; } = string.Empty;

        public string TranslatedText { get; set; } = string.Empty;

        public List<SelectListItem> Languages { get; set; } = new();
    }
}
