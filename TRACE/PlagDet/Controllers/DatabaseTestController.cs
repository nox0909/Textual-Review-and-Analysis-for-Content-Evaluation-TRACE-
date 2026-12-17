using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlagDet.Data;

namespace PlagDet.Controllers
{
    public class DatabaseTestController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DatabaseTestController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                bool connected = await _context.Database.CanConnectAsync();

                if (connected)
                {
                    return Content("SUCCESS! TRACE is connected to PlagDetDB!");
                }

                return Content("Database connection failed.");
            }
            catch (Exception ex)
            {
                return Content("ERROR: " + ex.Message);
            }
        }
    }
}