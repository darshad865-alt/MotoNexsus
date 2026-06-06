using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MotoNexus.Data;
using MotoNexus.Models;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MotoNexus.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        // Inject the database context
        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // Fetch the top 3-6 items from the database
            // You can order by ID descending to show the newest items first
            var featuredItems = await _context.Parts
                .Where(p => !p.IsDeleted)
                .OrderByDescending(p => p.Id)
                .Take(3)
                .ToListAsync();

            return View(featuredItems);
        }

        public IActionResult About()
        {
            return View();
        }
        public IActionResult Terms()
        {
            return View();
        }
    }
}