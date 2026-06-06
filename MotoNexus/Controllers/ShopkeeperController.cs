using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using MotoNexus.Data;
using MotoNexus.Models; // Ensure this matches where you saved the ViewModel
using MotoNexus.ViewModels;

namespace MotoNexus.Controllers
{
    public class ShopkeeperController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ShopkeeperController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Dashboard()
        {
            var userId = _userManager.GetUserId(User);

            // 1. Get ONLY the products belonging to this shopkeeper
            var myProducts = await _context.Parts
                .Where(p => !p.IsDeleted)
                .Where(p => p.SellerId == userId)
                .ToListAsync();

            var myDeletedProducts = await _context.Parts
                .Where(p => p.IsDeleted)
                .Where(p => p.SellerId == userId)
                .ToListAsync();
            // 2. Get ONLY Orders that contain this shopkeeper's products
            // We look into OrderItems, find items matching our SellerId, then get those Orders.
            var myOrderIds = await _context.OrderItems
                .Where(oi => _context.Parts.Any(p => p.Id == oi.PartId && p.SellerId == userId))
                .Select(oi => oi.OrderId)
                .Distinct()
                .ToListAsync();

            var myOrders = await _context.Orders
                .Where(o => myOrderIds.Contains(o.Id))
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            // 3. Split into Pending (Notifications) and History
            var viewModel = new ShopkeeperDashboardViewModel
            {
                DeletedProducts = myDeletedProducts,
                Products = myProducts,
                PendingOrders = myOrders.Where(o => o.Status == "Pending").ToList(),
                OrderHistory = myOrders.Where(o => o.Status != "Pending").ToList()
            };

            return View(viewModel);
        }

        [HttpPost]
        public async Task<IActionResult> ProcessOrder(int orderId, bool accept)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems) // We need the items to know what was bought
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null) return NotFound();

            if (accept)
            {
                order.Status = "Accepted";

                // DEDUCT INVENTORY
                foreach (var item in order.OrderItems)
                {
                    var part = await _context.Parts.FindAsync(item.PartId);
                    if (part != null)
                    {
                        // Subtract the ordered quantity from stock
                        part.StockQuantity -= item.Quantity;

                        // Optional: Ensure stock doesn't go below zero
                        if (part.StockQuantity < 0) part.StockQuantity = 0;
                    }
                }
            }
            else
            {
                order.Status = "Rejected";
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Dashboard));
        }
    }
}