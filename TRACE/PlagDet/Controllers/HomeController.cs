
using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using PlagDet.Models;
using PlagDet.Models.ViewModels;
using PlagDet.Data;

namespace PlagDet.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdClaim, out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            var totalDocuments = await _context.Documents
                .CountAsync(d => d.UserID == userId);

            var scanActivities = await (
                from h in _context.ScanHistory
                join d in _context.Documents
                    on h.DocumentID equals d.DocumentID
                join r in _context.PlagiarismResults
                    on h.ResultID equals r.ResultID
                where h.UserID == userId && d.UserID == userId
                select new DashboardActivityViewModel
                {
                    ResultID = r.ResultID,
                    FileType = d.FileType,
                    FileName = d.FileName,
                    ActivityType = r.Status.Contains("web")
                        ? "Web Search"
                        : "Plagiarism Scan",
                    Description = r.Status,
                    SimilarityPercentage = r.SimilarityPercentage,
                    ActivityDate = h.ScanDate,
                    IsTranslation = false
                }
            ).ToListAsync();

            var translationActivities = await (
                from t in _context.Translations
                join r in _context.PlagiarismResults
                    on t.ResultID equals r.ResultID
                join d in _context.Documents
                    on r.DocumentID equals d.DocumentID
                where d.UserID == userId
                select new DashboardActivityViewModel
                {
                    TranslationID = t.TranslationID,
                    ResultID = r.ResultID,
                    FileName = d.FileName,
                    FileType = d.FileType,
                    ActivityType = "Translation",
                    Description = t.TargetLanguage,
                    ActivityDate = t.TranslatedAt,
                    IsTranslation = true
                }
            ).ToListAsync();

            var recentActivities = scanActivities
                .Concat(translationActivities)
                .OrderByDescending(a => a.ActivityDate)
                .Take(3)
                .ToList();

            var viewModel = new DashboardViewModel
            {
                TotalDocuments = totalDocuments,
                TotalScans = scanActivities.Count,
                TotalTranslations = translationActivities.Count,
                RecentActivities = recentActivities
            };

            return View(viewModel);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}
