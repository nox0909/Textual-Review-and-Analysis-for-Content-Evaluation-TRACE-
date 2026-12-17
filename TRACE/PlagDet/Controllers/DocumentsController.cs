using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlagDet.Data;
using PlagDet.Models;
using PlagDet.Models.ViewModels;
using PlagDet.Services;
using System.Security.Claims;
using System.Text.RegularExpressions;
using UglyToad.PdfPig;
using XWPFDocument = NPOI.XWPF.UserModel.XWPFDocument;

namespace PlagDet.Controllers
{
    [Authorize]
    public class DocumentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;
        private readonly TavilySearchService _tavily;
        private readonly MyMemoryTranslationService _translation;

        public DocumentsController(
            ApplicationDbContext context,
            IWebHostEnvironment environment,
            TavilySearchService tavily,
            MyMemoryTranslationService translation)
        {
            _context = context;
            _environment = environment;
            _tavily = tavily;
            _translation = translation;
        }

        // Display upload page
        [HttpGet]
        public IActionResult Upload()
        {
            return View();
        }

        // Receive uploaded document
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upload(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                ModelState.AddModelError("", "Please choose a document.");
                return View();
            }

            if (file.Length > 10 * 1024 * 1024)
            {
                ModelState.AddModelError("", "File size must not exceed 10 MB.");
                return View();
            }

            var allowedExtensions = new[] { ".pdf", ".doc", ".docx", ".txt" };
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!allowedExtensions.Contains(extension))
            {
                ModelState.AddModelError("", "Only PDF, DOC, DOCX, and TXT files are allowed.");
                return View();
            }

            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
            {
                return Forbid();
            }

            var uploadsFolder = Path.Combine(
                _environment.WebRootPath,
                "uploads");

            Directory.CreateDirectory(uploadsFolder);

            var storedFileName = Guid.NewGuid().ToString() + extension;
            var filePath = Path.Combine(uploadsFolder, storedFileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var document = new PlagDet.Models.Document
            {
                UserID = userId,
                FileName = Path.GetFileName(file.FileName),
                FilePath = "/uploads/" + storedFileName,
                FileType = extension,
                UploadedAt = DateTime.Now
            };

            _context.Documents.Add(document);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Your document was uploaded successfully!";

            return RedirectToAction("Upload");
        }

        // Display documents belonging to the logged-in user
        [HttpGet]
        public async Task<IActionResult> CheckPlagiarism()
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
            {
                return Forbid();
            }

            var documents = await _context.Documents
                .Where(d => d.UserID == userId)
                .OrderByDescending(d => d.UploadedAt)
                .ToListAsync();

            return View(documents);
        }

        // Open a document inside TRACE
        [HttpGet]
        public async Task<IActionResult> Preview(int id)
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
            {
                return Forbid();
            }

            var document = await _context.Documents
                .FirstOrDefaultAsync(d =>
                    d.DocumentID == id &&
                    d.UserID == userId);

            if (document == null)
            {
                return NotFound();
            }

            var filePath = GetStoredFilePath(document);

            if (filePath == null || !System.IO.File.Exists(filePath))
            {
                return NotFound("The document file could not be found.");
            }

            var extension = Path.GetExtension(document.FileName).ToLowerInvariant();

            var viewModel = new DocumentPreviewViewModel
            {
                DocumentID = document.DocumentID,
                FileName = document.FileName,
                FileType = document.FileType ?? extension,
                UploadedAt = document.UploadedAt,
                IsPdf = extension == ".pdf"
            };

            try
            {
                if (extension == ".txt")
                {
                    viewModel.PreviewContent =
                        await System.IO.File.ReadAllTextAsync(filePath);
                }
                else if (extension == ".docx")
                {
                    using var stream = System.IO.File.OpenRead(filePath);
                    using var wordDocument = new XWPFDocument(stream);

                    viewModel.PreviewContent = string.Join(
                        Environment.NewLine,
                        wordDocument.Paragraphs.Select(p => p.ParagraphText));
                }
                else if (extension == ".doc")
                {
                    viewModel.PreviewContent =
                        "Preview for older .DOC files is not available yet. " +
                        "Please save this document as .DOCX and upload it again.";
                }
                else if (extension != ".pdf")
                {
                    return BadRequest("Unsupported document format.");
                }
            }
            catch
            {
                return BadRequest(
                    "TRACE could not read this document. The file may be damaged or unsupported.");
            }

            return View("Preview", viewModel);
        }

        // Supply the PDF to the built-in preview
        [HttpGet]
        public async Task<IActionResult> PreviewPdf(int id)
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
            {
                return Forbid();
            }

            var document = await _context.Documents
                .FirstOrDefaultAsync(d =>
                    d.DocumentID == id &&
                    d.UserID == userId);

            if (document == null)
            {
                return NotFound();
            }

            var extension = Path.GetExtension(document.FileName).ToLowerInvariant();

            if (extension != ".pdf")
            {
                return BadRequest("This document is not a PDF.");
            }

            var filePath = GetStoredFilePath(document);

            if (filePath == null || !System.IO.File.Exists(filePath))
            {
                return NotFound("The PDF file could not be found.");
            }

            var stream = System.IO.File.OpenRead(filePath);

            return File(stream, "application/pdf");
        }

        // Start plagiarism scan
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Scan(int id)
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
            {
                return Forbid();
            }

            var document = await _context.Documents
                .FirstOrDefaultAsync(d =>
                    d.DocumentID == id &&
                    d.UserID == userId);

            if (document == null)
            {
                return NotFound();
            }

            var targetPath = GetStoredFilePath(document);

            if (targetPath == null || !System.IO.File.Exists(targetPath))
            {
                return NotFound("The document file could not be found.");
            }

            string targetText;

            try
            {
                targetText = ExtractDocumentText(targetPath, document.FileName);
            }
            catch
            {
                TempData["ScanError"] =
                    "TRACE could not read this document. Please check that the file is valid.";

                return RedirectToAction("Preview", new { id });
            }

            if (string.IsNullOrWhiteSpace(targetText))
            {
                TempData["ScanError"] =
                    "No readable text was found. Scanned image-only PDFs are not supported yet.";

                return RedirectToAction("Preview", new { id });
            }

            var targetShingles = CreateShingles(targetText);

            if (targetShingles.Count == 0)
            {
                TempData["ScanError"] =
                    "The document does not contain enough readable text to scan.";

                return RedirectToAction("Preview", new { id });
            }

            var otherDocuments = await _context.Documents
                .Where(d =>
                    d.UserID == userId &&
                    d.DocumentID != document.DocumentID)
                .ToListAsync();

            var matchedSources = new List<MatchedSource>();

            foreach (var sourceDocument in otherDocuments)
            {
                var sourcePath = GetStoredFilePath(sourceDocument);

                if (sourcePath == null || !System.IO.File.Exists(sourcePath))
                {
                    continue;
                }

                string sourceText;

                try
                {
                    sourceText = ExtractDocumentText(
                        sourcePath,
                        sourceDocument.FileName);
                }
                catch
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(sourceText))
                {
                    continue;
                }

                var sourceShingles = CreateShingles(sourceText);

                if (sourceShingles.Count == 0)
                {
                    continue;
                }

                decimal similarity = CalculateSimilarity(
                    targetShingles,
                    sourceShingles);

                if (similarity > 0)
                {
                    string matchedText = FindMatchingPassages(
                        targetText,
                        sourceText,
                        targetShingles,
                        sourceShingles);

                    matchedSources.Add(new MatchedSource
                    {
                        SourceTitle = sourceDocument.FileName,
                        SourceURL = null,
                        SimilarityPercentage = similarity,
                        MatchedText = matchedText
                    });
                }
            }

            matchedSources = matchedSources
                .OrderByDescending(s => s.SimilarityPercentage)
                .Take(10)
                .ToList();

            decimal highestSimilarity = matchedSources.Count > 0
                ? matchedSources.Max(s => s.SimilarityPercentage)
                : 0m;

            var result = new PlagiarismResult
            {
                DocumentID = document.DocumentID,
                SimilarityPercentage = highestSimilarity,
                Status = matchedSources.Count > 0
                    ? "Potential matches found"
                    : "No matches found",
                CheckedAt = DateTime.Now
            };

            _context.PlagiarismResults.Add(result);
            await _context.SaveChangesAsync();

            var history = new ScanHistory
            {
                UserID = userId,
                DocumentID = document.DocumentID,
                ResultID = result.ResultID,
                ScanDate = DateTime.Now
            };

            _context.ScanHistory.Add(history);
            await _context.SaveChangesAsync();

            foreach (var source in matchedSources)
            {
                source.ResultID = result.ResultID;
            }

            if (matchedSources.Count > 0)
            {
                _context.MatchedSources.AddRange(matchedSources);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(
                "Results",
                new { id = result.ResultID });
        }

        // Scan uploaded document against websites found on the internet
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ScanWeb(int id)
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
            {
                return Forbid();
            }

            var document = await _context.Documents
                .FirstOrDefaultAsync(d =>
                    d.DocumentID == id &&
                    d.UserID == userId);

            if (document == null)
            {
                return NotFound();
            }

            var targetPath = GetStoredFilePath(document);

            if (targetPath == null || !System.IO.File.Exists(targetPath))
            {
                return NotFound("The document file could not be found.");
            }

            string targetText;

            try
            {
                targetText = ExtractDocumentText(targetPath, document.FileName);
            }
            catch
            {
                TempData["ScanError"] =
                    "TRACE could not read this document.";

                return RedirectToAction("Preview", new { id });
            }

            if (string.IsNullOrWhiteSpace(targetText))
            {
                TempData["ScanError"] =
                    "No readable text was found in this document.";

                return RedirectToAction("Preview", new { id });
            }

            var targetShingles = CreateShingles(targetText);

            if (targetShingles.Count == 0)
            {
                TempData["ScanError"] =
                    "The document does not contain enough text to scan.";

                return RedirectToAction("Preview", new { id });
            }

            try
            {
                var searchQuery = Regex
                    .Split(targetText, @"(?<=[.!?])\s+|\r?\n+")
                    .Where(sentence => sentence.Trim().Length >= 30)
                    .OrderByDescending(sentence => sentence.Length)
                    .Take(3);

                string query = string.Join(" ", searchQuery);

                if (query.Length > 500)
                {
                    query = query.Substring(0, 500);
                }

                if (string.IsNullOrWhiteSpace(query))
                {
                    query = targetText.Substring(
                        0, Math.Min(targetText.Length, 500));
                }

                var searchResults = await _tavily.SearchAsync(query);

                var validSearchResults = searchResults
                    .Where(r =>
                        !string.IsNullOrWhiteSpace(r.Url) &&
                        Uri.TryCreate(r.Url, UriKind.Absolute, out var uri) &&
                        (uri.Scheme == Uri.UriSchemeHttp ||
                         uri.Scheme == Uri.UriSchemeHttps))
                    .Take(5)
                    .ToList();

                if (validSearchResults.Count == 0)
                {
                    TempData["ScanError"] =
                        "Tavily could not find relevant websites for this document.";

                    return RedirectToAction("Preview", new { id });
                }

                var urls = validSearchResults
                    .Select(r => r.Url)
                    .Distinct()
                    .ToList();

                var extractedResults = await _tavily.ExtractAsync(urls);

                var matchedSources = new List<MatchedSource>();

                foreach (var extracted in extractedResults)
                {
                    if (string.IsNullOrWhiteSpace(extracted.RawContent))
                    {
                        continue;
                    }

                    var sourceShingles = CreateShingles(extracted.RawContent);

                    if (sourceShingles.Count == 0)
                    {
                        continue;
                    }

                    decimal similarity = CalculateSimilarity(
                        targetShingles,
                        sourceShingles);

                    if (similarity <= 0)
                    {
                        continue;
                    }

                    var searchResult = validSearchResults
                        .FirstOrDefault(r => r.Url == extracted.Url);

                    string matchedText = FindMatchingPassages(
                        targetText,
                        extracted.RawContent,
                        targetShingles,
                        sourceShingles);

                    matchedSources.Add(new MatchedSource
                    {
                        SourceTitle = string.IsNullOrWhiteSpace(searchResult?.Title)
                            ? extracted.Url
                            : searchResult.Title,
                        SourceURL = extracted.Url,
                        SimilarityPercentage = similarity,
                        MatchedText = matchedText
                    });
                }

                matchedSources = matchedSources
                    .OrderByDescending(s => s.SimilarityPercentage)
                    .Take(10)
                    .ToList();

                decimal highestSimilarity = matchedSources.Count > 0
                    ? matchedSources.Max(s => s.SimilarityPercentage)
                    : 0m;

                var result = new PlagiarismResult
                {
                    DocumentID = document.DocumentID,
                    SimilarityPercentage = highestSimilarity,
                    Status = matchedSources.Count > 0
                        ? "Potential web matches found"
                        : "No web matches found",
                    CheckedAt = DateTime.Now
                };

                _context.PlagiarismResults.Add(result);
                await _context.SaveChangesAsync();

                var history = new ScanHistory
                {
                    UserID = userId,
                    DocumentID = document.DocumentID,
                    ResultID = result.ResultID,
                    ScanDate = DateTime.Now
                };

                _context.ScanHistory.Add(history);
                await _context.SaveChangesAsync();

                foreach (var source in matchedSources)
                {
                    source.ResultID = result.ResultID;
                }

                if (matchedSources.Count > 0)
                {
                    _context.MatchedSources.AddRange(matchedSources);
                    await _context.SaveChangesAsync();
                }

                return RedirectToAction(
                    "Results",
                    new { id = result.ResultID });
            }
            catch
            {
                TempData["ScanError"] =
                    "The web scan could not be completed. Please try again.";

                return RedirectToAction("Preview", new { id });
            }
        }

        // Open translation for the user's most recently scanned document
        [HttpGet]
        public async Task<IActionResult> TranslateLatest()
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
            {
                return Forbid();
            }

            var latestResult = await _context.PlagiarismResults
                .Join(
                    _context.Documents,
                    r => r.DocumentID,
                    d => d.DocumentID,
                    (r, d) => new { Result = r, Document = d })
                .Where(x => x.Document.UserID == userId)
                .OrderByDescending(x => x.Result.CheckedAt)
                .ThenByDescending(x => x.Result.ResultID)
                .Select(x => x.Result.ResultID)
                .FirstOrDefaultAsync();

            if (latestResult == 0)
            {
                TempData["TranslationError"] =
                    "Please upload and scan a document before using Translation.";

                return RedirectToAction("CheckPlagiarism");
            }

            return RedirectToAction(
                "Translate",
                new { id = latestResult, mode = "document" });
        }

        // Display all uploaded documents in the Translation Library
        [HttpGet]
        public async Task<IActionResult> TranslationLibrary()
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
            {
                return Forbid();
            }

            var viewModel = new TranslationLibraryViewModel
            {
                Documents = await _context.Documents
                    .Where(d => d.UserID == userId)
                    .OrderByDescending(d => d.UploadedAt)
                    .Select(d => new TranslationDocumentViewModel
                    {
                        DocumentID = d.DocumentID,
                        FileName = d.FileName,
                        FileType = d.FileType,
                        UploadedAt = d.UploadedAt,

                        LatestResultID = _context.PlagiarismResults
                            .Where(r =>
                                r.DocumentID == d.DocumentID &&
                                r.Status != "Translation only - not scanned")
                            .OrderByDescending(r => r.CheckedAt)
                            .ThenByDescending(r => r.ResultID)
                            .Select(r => (int?)r.ResultID)
                            .FirstOrDefault()
                    })
                    .ToListAsync()
            };

            return View("TranslationLibrary", viewModel);
        }

        // Start translating a document that has not been scanned
        [HttpGet]
        public async Task<IActionResult> TranslateDocument(int id)
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
            {
                return Forbid();
            }

            var document = await _context.Documents
                .FirstOrDefaultAsync(d =>
                    d.DocumentID == id &&
                    d.UserID == userId);

            if (document == null)
            {
                return NotFound();
            }

            var translationRecord = await _context.PlagiarismResults
                .Where(r =>
                    r.DocumentID == document.DocumentID &&
                    r.Status == "Translation only - not scanned")
                .OrderByDescending(r => r.ResultID)
                .FirstOrDefaultAsync();

            if (translationRecord == null)
            {
                translationRecord = new PlagiarismResult
                {
                    DocumentID = document.DocumentID,
                    SimilarityPercentage = 0m,
                    Status = "Translation only - not scanned",
                    CheckedAt = null
                };

                _context.PlagiarismResults.Add(translationRecord);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(
                "Translate",
                new { id = translationRecord.ResultID, mode = "document" });
        }

        // Display the translation page
        [HttpGet]
        public async Task<IActionResult> Translate(int id, string mode = "document")
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
            {
                return Forbid();
            }

            var record = await _context.PlagiarismResults
                .Join(
                    _context.Documents,
                    r => r.DocumentID,
                    d => d.DocumentID,
                    (r, d) => new { Result = r, Document = d })
                .FirstOrDefaultAsync(x =>
                    x.Result.ResultID == id &&
                    x.Document.UserID == userId);

            if (record == null)
            {
                return NotFound();
            }

            mode = mode?.ToLowerInvariant() == "passages"
                ? "passages"
                : "document";

            string originalText;

            try
            {
                originalText = await GetTranslationSourceText(
                    id,
                    mode,
                    record.Document);
            }
            catch
            {
                return BadRequest(
                    "TRACE could not read the document for translation.");
            }

            if (string.IsNullOrWhiteSpace(originalText))
            {
                TempData["TranslationError"] =
                    mode == "passages"
                    ? "No matching passages were found to translate."
                    : "No readable text was found in this document.";

                return RedirectToAction("Results", new { id });
            }

            var viewModel = new TranslationViewModel
            {
                ResultID = id,
                DocumentID = record.Document.DocumentID,
                FileName = record.Document.FileName,
                Mode = mode,
                OriginalText = originalText,
                TargetLanguage = "tl",
                Languages = GetTranslationLanguages()
            };

            return View("Translate", viewModel);
        }

        // Translate and save the selected text
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Translate(
            int resultId,
            string mode,
            string targetLanguage)
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
            {
                return Forbid();
            }

            var record = await _context.PlagiarismResults
                .Join(
                    _context.Documents,
                    r => r.DocumentID,
                    d => d.DocumentID,
                    (r, d) => new { Result = r, Document = d })
                .FirstOrDefaultAsync(x =>
                    x.Result.ResultID == resultId &&
                    x.Document.UserID == userId);

            if (record == null)
            {
                return NotFound();
            }

            mode = mode?.ToLowerInvariant() == "passages"
                ? "passages"
                : "document";

            var languages = GetTranslationLanguages();

            var viewModel = new TranslationViewModel
            {
                ResultID = resultId,
                DocumentID = record.Document.DocumentID,
                FileName = record.Document.FileName,
                Mode = mode,
                TargetLanguage = targetLanguage ?? "tl",
                Languages = languages
            };

            if (!languages.Any(l => l.Value == targetLanguage))
            {
                ModelState.AddModelError(
                    "TargetLanguage",
                    "Please select a valid target language.");

                return View("Translate", viewModel);
            }

            string originalText;

            try
            {
                originalText = await GetTranslationSourceText(
                    resultId,
                    mode,
                    record.Document);
            }
            catch
            {
                ModelState.AddModelError(
                    "",
                    "TRACE could not read the document for translation.");

                return View("Translate", viewModel);
            }

            if (string.IsNullOrWhiteSpace(originalText))
            {
                ModelState.AddModelError(
                    "",
                    "There is no readable text available to translate.");

                return View("Translate", viewModel);
            }

            try
            {
                string translatedText = await _translation.TranslateAsync(
                    originalText,
                    "en",
                    targetLanguage);

                var translation = new Translation
                {
                    ResultID = resultId,
                    OriginalText = originalText,
                    TranslatedText = translatedText,
                    TargetLanguage = targetLanguage,
                    TranslatedAt = DateTime.Now
                };

                _context.Translations.Add(translation);
                await _context.SaveChangesAsync();

                viewModel.OriginalText = originalText;
                viewModel.TranslatedText = translatedText;

                return View("Translate", viewModel);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(
                    "",
                    "Translation error: " + ex.Message);

                viewModel.OriginalText = originalText;

                return View("Translate", viewModel);
            }
        }

        // Get the text that needs to be translated
        private async Task<string> GetTranslationSourceText(
            int resultId,
            string mode,
            PlagDet.Models.Document document)
        {
            if (mode == "passages")
            {
                var passages = await _context.MatchedSources
                    .Where(s =>
                        s.ResultID == resultId &&
                        s.MatchedText != null &&
                        s.MatchedText != "")
                    .Select(s => s.MatchedText)
                    .ToListAsync();

                return string.Join(
                    Environment.NewLine + Environment.NewLine,
                    passages
                        .Where(p => !string.IsNullOrWhiteSpace(p))
                        .Distinct(StringComparer.OrdinalIgnoreCase));
            }

            var filePath = GetStoredFilePath(document);

            if (filePath == null || !System.IO.File.Exists(filePath))
            {
                throw new FileNotFoundException(
                    "The uploaded document could not be found.");
            }

            return ExtractDocumentText(filePath, document.FileName);
        }

        // Available translation languages
        private List<SelectListItem> GetTranslationLanguages()
        {
            return new List<SelectListItem>
            {
                new SelectListItem { Text = "Filipino", Value = "tl" },
                new SelectListItem { Text = "English", Value = "en" },
                new SelectListItem { Text = "Spanish", Value = "es" },
                new SelectListItem { Text = "French", Value = "fr" },
                new SelectListItem { Text = "German", Value = "de" },
                new SelectListItem { Text = "Japanese", Value = "ja" },
                new SelectListItem { Text = "Korean", Value = "ko" },
                new SelectListItem { Text = "Chinese (Simplified)", Value = "zh-CN" },
                new SelectListItem { Text = "Arabic", Value = "ar" },
                new SelectListItem { Text = "Italian", Value = "it" },
                new SelectListItem { Text = "Portuguese", Value = "pt" },
                new SelectListItem { Text = "Russian", Value = "ru" },
                new SelectListItem { Text = "Indonesian", Value = "id" },
                new SelectListItem { Text = "Thai", Value = "th" },
                new SelectListItem { Text = "Vietnamese", Value = "vi" }
            };
        }

        // Display the logged-in user's scan and translation history
        [HttpGet]
        public async Task<IActionResult> History()
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
            {
                return Forbid();
            }

            var scanHistory = await (
                from h in _context.ScanHistory
                join d in _context.Documents
                    on h.DocumentID equals d.DocumentID
                join r in _context.PlagiarismResults
                    on h.ResultID equals r.ResultID
                where h.UserID == userId && d.UserID == userId
                select new ScanHistoryItemViewModel
                {
                    HistoryID = h.HistoryID,
                    DocumentID = d.DocumentID,
                    ResultID = r.ResultID,
                    FileName = d.FileName,
                    FileType = d.FileType,
                    SimilarityPercentage = r.SimilarityPercentage,
                    Status = r.Status,
                    ScanDate = h.ScanDate,
                    ScanType = r.Status.Contains("web")
                        ? "Web Search"
                        : "Uploaded Documents",
                    IsTranslation = false
                }
            ).ToListAsync();

            var translationHistory = await (
                from t in _context.Translations
                join r in _context.PlagiarismResults
                    on t.ResultID equals r.ResultID
                join d in _context.Documents
                    on r.DocumentID equals d.DocumentID
                where d.UserID == userId
                select new ScanHistoryItemViewModel
                {
                    TranslationID = t.TranslationID,
                    DocumentID = d.DocumentID,
                    ResultID = r.ResultID,
                    FileName = d.FileName,
                    FileType = d.FileType,
                    SimilarityPercentage = 0,
                    Status = "Translation completed",
                    ScanType = "Translation",
                    ScanDate = t.TranslatedAt,
                    IsTranslation = true,
                    TargetLanguage = t.TargetLanguage
                }
            ).ToListAsync();

            var allHistory = scanHistory
                .Concat(translationHistory)
                .OrderByDescending(x => x.ScanDate)
                .ToList();

            var viewModel = new ScanHistoryViewModel
            {
                History = allHistory
            };

            return View(viewModel);
        }

        // Open a previously saved translation from History
        [HttpGet]
        public async Task<IActionResult> ViewTranslation(int id)
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
            {
                return Forbid();
            }

            var record = await (
                from t in _context.Translations
                join r in _context.PlagiarismResults
                    on t.ResultID equals r.ResultID
                join d in _context.Documents
                    on r.DocumentID equals d.DocumentID
                where t.TranslationID == id && d.UserID == userId
                select new
                {
                    Translation = t,
                    Document = d
                }
            ).FirstOrDefaultAsync();

            if (record == null)
            {
                return NotFound();
            }

            var viewModel = new TranslationViewModel
            {
                ResultID = record.Translation.ResultID,
                DocumentID = record.Document.DocumentID,
                FileName = record.Document.FileName,
                Mode = "document",
                OriginalText = record.Translation.OriginalText,
                TranslatedText = record.Translation.TranslatedText,
                TargetLanguage = record.Translation.TargetLanguage,
                Languages = GetTranslationLanguages()
            };

            ViewData["Title"] = "View Translation";

            return View("Translate", viewModel);
        }

        // Display plagiarism scan results
        [HttpGet]
        public async Task<IActionResult> Results(int id)
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
            {
                return Forbid();
            }

            var result = await _context.PlagiarismResults
                .Join(
                    _context.Documents,
                    r => r.DocumentID,
                    d => d.DocumentID,
                    (r, d) => new { Result = r, Document = d })
                .Where(x =>
                    x.Result.ResultID == id &&
                    x.Document.UserID == userId)
                .Select(x => new PlagiarismResultViewModel
                {
                    ResultID = x.Result.ResultID,
                    DocumentID = x.Document.DocumentID,
                    FileName = x.Document.FileName,
                    SimilarityPercentage = x.Result.SimilarityPercentage,
                    Status = x.Result.Status,
                    CheckedAt = x.Result.CheckedAt
                })
                .FirstOrDefaultAsync();

            if (result == null)
            {
                return NotFound();
            }

            result.MatchedSources = await _context.MatchedSources
                .Where(s => s.ResultID == result.ResultID)
                .OrderByDescending(s => s.SimilarityPercentage)
                .Select(s => new MatchedSourceViewModel
                {
                    SourceTitle = s.SourceTitle,
                    SourceURL = s.SourceURL,
                    SimilarityPercentage = s.SimilarityPercentage,
                    MatchedText = s.MatchedText
                })
                .ToListAsync();

            return View(result);
        }

        // Extract text from supported document formats
        private string ExtractDocumentText(string filePath, string fileName)
        {
            var extension = Path.GetExtension(fileName).ToLowerInvariant();

            if (extension == ".txt")
            {
                return System.IO.File.ReadAllText(filePath);
            }

            if (extension == ".docx")
            {
                using var stream = System.IO.File.OpenRead(filePath);
                using var wordDocument = new XWPFDocument(stream);

                return string.Join(
                    Environment.NewLine,
                    wordDocument.Paragraphs.Select(p => p.ParagraphText));
            }

            if (extension == ".pdf")
            {
                using var pdfDocument = PdfDocument.Open(filePath);

                return string.Join(
                    Environment.NewLine,
                    pdfDocument.GetPages().Select(page => page.Text));
            }

            throw new NotSupportedException(
                "This document format cannot currently be scanned. Please use PDF, DOCX, or TXT.");
        }

        // Create groups of consecutive words for comparison
        private HashSet<string> CreateShingles(string text)
        {
            var words = Regex
                .Split(text.ToLowerInvariant(), @"[^\p{L}\p{N}]+")
                .Where(word => word.Length > 0)
                .ToList();

            int shingleSize = words.Count >= 5 ? 3 :
                              words.Count >= 2 ? 2 : 1;

            var shingles = new HashSet<string>();

            for (int i = 0; i <= words.Count - shingleSize; i++)
            {
                shingles.Add(string.Join(
                    " ",
                    words.Skip(i).Take(shingleSize)));
            }

            return shingles;
        }

        // Find matching sentences or shared word sequences
        private string FindMatchingPassages(
            string targetText,
            string sourceText,
            HashSet<string> targetShingles,
            HashSet<string> sourceShingles)
        {
            var sourceSentences = Regex
                .Split(sourceText, @"(?<=[.!?])\s+|\r?\n+")
                .Select(sentence => new
                {
                    Original = sentence.Trim(),
                    Normalized = NormalizeSentence(sentence)
                })
                .Where(sentence => sentence.Normalized.Length > 0)
                .Select(sentence => sentence.Normalized)
                .ToHashSet();

            var matchingSentences = Regex
                .Split(targetText, @"(?<=[.!?])\s+|\r?\n+")
                .Select(sentence => new
                {
                    Original = sentence.Trim(),
                    Normalized = NormalizeSentence(sentence)
                })
                .Where(sentence =>
                    sentence.Normalized.Length > 0 &&
                    sourceSentences.Contains(sentence.Normalized))
                .Select(sentence => sentence.Original)
                .Distinct()
                .Take(30)
                .ToList();

            if (matchingSentences.Count > 0)
            {
                return string.Join(
                    Environment.NewLine + Environment.NewLine,
                    matchingSentences);
            }

            var sharedShingles = targetShingles
                .Intersect(sourceShingles)
                .OrderBy(shingle => shingle)
                .Take(30)
                .ToList();

            return string.Join(
                Environment.NewLine,
                sharedShingles);
        }

        // Normalize sentences so punctuation and capitalization do not matter
        private string NormalizeSentence(string sentence)
        {
            var normalized = Regex.Replace(
                sentence.ToLowerInvariant(),
                @"[^\p{L}\p{N}]+",
                " ");

            return Regex.Replace(normalized, @"\s+", " ").Trim();
        }

        // Calculate Jaccard similarity
        private decimal CalculateSimilarity(
            HashSet<string> first,
            HashSet<string> second)
        {
            if (first.Count == 0 || second.Count == 0)
            {
                return 0m;
            }

            int intersection = first.Intersect(second).Count();
            int union = first.Union(second).Count();

            if (union == 0)
            {
                return 0m;
            }

            return Math.Round(
                (decimal)intersection / union * 100m,
                2);
        }

        // Delete a document and all its related records
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteDocument(int id)
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
            {
                return Forbid();
            }

            var document = await _context.Documents
                .FirstOrDefaultAsync(d =>
                    d.DocumentID == id &&
                    d.UserID == userId);

            if (document == null)
            {
                return NotFound();
            }

            var filePath = GetStoredFilePath(document);

            // Get IDs of all results belonging to this document.
            var resultIds = await _context.PlagiarismResults
                .Where(r => r.DocumentID == id)
                .Select(r => r.ResultID)
                .ToListAsync();

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                // 1. Delete translations first.
                await _context.Translations
                    .Where(t => resultIds.Contains(t.ResultID))
                    .ExecuteDeleteAsync();

                // 2. Delete matched sources.
                await _context.MatchedSources
                    .Where(s => resultIds.Contains(s.ResultID))
                    .ExecuteDeleteAsync();

                // 3. Delete scan history.
                await _context.ScanHistory
                    .Where(h =>
                        h.DocumentID == id &&
                        h.UserID == userId)
                    .ExecuteDeleteAsync();

                // 4. Delete plagiarism results.
                await _context.PlagiarismResults
                    .Where(r => r.DocumentID == id)
                    .ExecuteDeleteAsync();

                // 5. Delete the document itself.
                await _context.Documents
                    .Where(d =>
                        d.DocumentID == id &&
                        d.UserID == userId)
                    .ExecuteDeleteAsync();

                // Commit only after every database deletion succeeds.
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }

            // Delete the uploaded physical file after the database transaction.
            if (filePath != null && System.IO.File.Exists(filePath))
            {
                try
                {
                    System.IO.File.Delete(filePath);
                }
                catch
                {
                    TempData["SuccessMessage"] =
                        "The document was removed from TRACE, but its stored file could not be deleted.";

                    return RedirectToAction("CheckPlagiarism");
                }
            }

            TempData["SuccessMessage"] =
                "Your document and its related records were successfully deleted.";

            return RedirectToAction("CheckPlagiarism");
        }

        // Safely locate a file in the uploads folder
        private string? GetStoredFilePath(PlagDet.Models.Document document)
        {
            var uploadsFolder = Path.GetFullPath(
                Path.Combine(_environment.WebRootPath, "uploads"));

            var storedFileName = Path.GetFileName(document.FilePath);

            if (string.IsNullOrWhiteSpace(storedFileName))
            {
                return null;
            }

            var fullPath = Path.GetFullPath(
                Path.Combine(uploadsFolder, storedFileName));

            if (!fullPath.StartsWith(
                uploadsFolder + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return fullPath;
        }
    }
}