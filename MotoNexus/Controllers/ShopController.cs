using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MotoNexus.Data;
using MotoNexus.Models;
using System.Linq;
using System.Threading.Tasks;

namespace MotoNexus.Controllers
{
    public class ShopController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ShopController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string category, string sortOrder, string searchString)
        {
            // 1. Get only categories that actually exist in the database
            var distinctCategories = await _context.Parts
                .Where(p => !p.IsDeleted)
                .Select(p => p.Category)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();


            ViewBag.Categories = distinctCategories;
            ViewBag.CurrentCategory = category;

            // 2. Build the query for products
            var partsQuery = _context.Parts
                .Where(p => !p.IsDeleted)
                .AsQueryable();

            if (!string.IsNullOrEmpty(category))
            {
                partsQuery = partsQuery.Where(p => p.Category == category);
            }

            if (!string.IsNullOrEmpty(searchString))
            {
                partsQuery = partsQuery.Where(p => p.Name.Contains(searchString));
            }

            // 3. Apply Sorting
            partsQuery = sortOrder switch
            {
                "price_asc" => partsQuery.OrderBy(p => p.Price),
                "price_desc" => partsQuery.OrderByDescending(p => p.Price),
                "name_desc" => partsQuery.OrderByDescending(p => p.Name),
                _ => partsQuery.OrderBy(p => p.Name),
            };

            var partsList = await partsQuery.Include(p => p.AdditionalImages).ToListAsync();

            return View(partsList);
        }

        public async Task<IActionResult> Details(int id)
        {
            var part = await _context.Parts
                .Include(p => p.Seller)
                .Include(p => p.AdditionalImages)
                .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);

            if (part == null)
            {
                return NotFound();
            }

            return View(part);
        }
    }
}