using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MotoNexus.Data;
using MotoNexus.Models;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MotoNexus.Controllers
{
    public class SearchController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SearchController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetSuggestions(string term, string category = "All")
        {
            if (string.IsNullOrWhiteSpace(term) || term.Length < 1)
                return Json(new { products = new List<object>(), posts = new List<object>() });

            var termLower = term.ToLower();

            // 1. Search Products (Prioritized)
            // Apply IsDeleted filter immediately at the start of the query
            var productQuery = _context.Parts
                .Where(p => !p.IsDeleted)
                .AsQueryable();

            // Filter by category if one is specified
            if (category != "All" && category != "Forum")
            {
                productQuery = productQuery.Where(p => p.Category == category);
            }

            var products = await productQuery
                .Where(p => p.Name.ToLower().Contains(termLower) || p.Brand.ToLower().Contains(termLower))
                .Select(p => new {
                    id = p.Id,
                    title = p.Name,
                    brand = p.Brand,
                    image = p.ImageUrl ?? "/img/placeholder-part.jpg",
                    url = $"/Shop/Details/{p.Id}"
                })
                .Take(5)
                .ToListAsync();

            // 2. Search Forum Posts (Only if category is "All" or "Forum")
            var posts = new List<dynamic>();
            if (category == "All" || category == "Forum")
            {
                posts = await _context.ForumPosts
                    .Where(p => p.Title.ToLower().Contains(termLower))
                    .Select(p => new {
                        id = p.Id,
                        title = p.Title,
                        url = $"/Forum/Details/{p.Id}"
                    })
                    .Take(5)
                    .Cast<dynamic>()
                    .ToListAsync();
            }

            return Json(new { products, posts });
        }
    }
}