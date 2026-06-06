using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MotoNexus.Data;
using System.Linq;
using System.Threading.Tasks;

namespace MotoNexus.ViewComponents
{
    public class SearchCategoryViewComponent : ViewComponent
    {
        private readonly ApplicationDbContext _context;

        public SearchCategoryViewComponent(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            // Fetch unique categories existing in the database
            var categories = await _context.Parts
                .Select(p => p.Category)
                .Distinct()
                .Where(c => !string.IsNullOrEmpty(c))
                .OrderBy(c => c)
                .ToListAsync();

            return View(categories);
        }
    }
}