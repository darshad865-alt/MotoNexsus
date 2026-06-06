using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MotoNexus.Data;
using MotoNexus.Models;
using System.Security.Claims;

namespace MotoNexus.Controllers
{
    [Authorize]
    public class CartController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CartController(ApplicationDbContext context)
        {
            _context = context;
        }

        private string GetUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier);

        public IActionResult Index()
        {
            var userId = GetUserId();
            var cartItems = _context.CartItems
                    .Include(c => c.Part)
                    .Where(c => c.UserId == userId && (c.Part == null || !c.Part.IsDeleted))
                    .ToList();
            return View(cartItems);
        }
        [HttpPost]
        public IActionResult AddToCart(int productId, string size, int quantity = 1)
        {
            var part = _context.Parts.Find(productId);
            if (part == null || part.IsDeleted) 
                return Json(new { success = false, message = "Part not found or no longer available" });

            var userId = GetUserId();

            var existingItem = _context.CartItems.FirstOrDefault(c =>
                c.PartId == productId &&
                c.SelectedSize == size &&
                c.UserId == userId);

            if (existingItem != null)
            {
                existingItem.Quantity += quantity;
            }
            else
            {
                _context.CartItems.Add(new CartItem
                {
                    UserId = userId,
                    PartId = part.Id, // Fix: Use PartId here
                    ProductName = part.Name,
                    Price = part.Price,
                    ImageUrl = part.ImageUrl,
                    Quantity = quantity,
                    SelectedSize = size ?? "N/A"
                });
            }

            _context.SaveChanges();

            var totalCount = _context.CartItems.Where(c => c.UserId == userId).Sum(x => x.Quantity);
            return Json(new { success = true, itemCount = totalCount });
        }
        [HttpPost]
        public IActionResult RemoveFromCart(int cartItemId)
        {
            var userId = GetUserId();
            var item = _context.CartItems.FirstOrDefault(c => c.Id == cartItemId && c.UserId == userId);

            if (item != null)
            {
                _context.CartItems.Remove(item);
                _context.SaveChanges();
                return Json(new { success = true });
            }

            return Json(new { success = false });
        }
        [HttpPost]
        public async Task<IActionResult> UpdateQuantity(int cartItemId, int quantity)
        {
            var item = await _context.CartItems.FindAsync(cartItemId);

            if (item == null || quantity < 1)
            {
                return Json(new { success = false });
            }

            // Update the quantity in the database
            item.Quantity = quantity;

            // Total is usually a calculated property (Price * Quantity) 
            // in the model, so it will update automatically on refresh.

            await _context.SaveChangesAsync();

            return Json(new { success = true });
        }
    }
}