using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using MotoNexus.Data;
using MotoNexus.Models;
using Microsoft.AspNetCore.Authorization;

namespace MotoNexus.Controllers
{
    [Authorize]
    public class CheckoutController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public CheckoutController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            var cartItems = await _context.CartItems
                .Where(c => c.UserId == userId)
                .ToListAsync();

            var user = await _userManager.GetUserAsync(User);

            decimal subtotal = cartItems?.Sum(i => i.Price * i.Quantity) ?? 0m;

            ViewBag.CartItems = cartItems ?? new List<CartItem>();
            ViewBag.Total = subtotal;
            ViewBag.HasStoredProfile = !string.IsNullOrEmpty(user?.Address);

            var model = new Order
            {
                FullName = user?.FullName,
                PhoneNumber = user?.PhoneNumber,
                Address = user?.Address,
                City = "Rawalpindi"
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceOrder(Order model)
        {
            var user = await _userManager.GetUserAsync(User);
            var userId = _userManager.GetUserId(User);

            // Force values to prevent default framework tracking from corrupting ModelState
            model.UserId = userId ?? "";
            model.Status = "Pending";
            if (string.IsNullOrEmpty(model.City))
            {
                model.City = "Rawalpindi";
            }

            // Clear internal model fields that aren't provided by the form inputs
            ModelState.Remove("UserId");
            ModelState.Remove("Status");
            ModelState.Remove("City");
            ModelState.Remove("OrderItems");
            ModelState.Remove("User");

            // Enforce explicit checks for your visible inputs
            if (string.IsNullOrWhiteSpace(model.Address))
            {
                ModelState.AddModelError("Address", "Shipping address is strictly required to place an order.");
            }

            if (string.IsNullOrWhiteSpace(model.PhoneNumber))
            {
                ModelState.AddModelError("PhoneNumber", "A phone number is required so we can contact you regarding delivery.");
            }

            if (!ModelState.IsValid)
            {
                var currentCartItems = await _context.CartItems
                    .Where(c => c.UserId == userId)
                    .ToListAsync();

                ViewBag.CartItems = currentCartItems ?? new List<CartItem>();
                ViewBag.HasStoredProfile = !string.IsNullOrEmpty(user?.Address);
                ViewBag.Total = currentCartItems?.Sum(i => i.Price * i.Quantity) ?? 0m;

                TempData["Error"] = "Please fill in all required fields before checking out.";
                return View("Index", model);
            }

            // Fetch active cart items
            var cartItems = await _context.CartItems
                .Where(c => c.UserId == userId)
                .ToListAsync();

            if (cartItems == null || !cartItems.Any())
            {
                TempData["Error"] = "Your cart is empty or the items are no longer available.";
                return RedirectToAction("Index", "Cart");
            }

            decimal subtotal = cartItems.Sum(i => i.Price * i.Quantity);

            // Assign definitive properties to instance block before database insertion
            model.OrderDate = DateTime.Now;
            model.TotalAmount = subtotal + 95;

            if (user != null)
            {
                if (string.IsNullOrEmpty(user.Address)) user.Address = model.Address;
                if (string.IsNullOrEmpty(user.PhoneNumber)) user.PhoneNumber = model.PhoneNumber;
                if (string.IsNullOrEmpty(user.FullName)) user.FullName = model.FullName;

                await _userManager.UpdateAsync(user);
            }

            _context.Orders.Add(model);
            await _context.SaveChangesAsync(); // Generates the model.Id

            // Map cart items directly to structural order records
            foreach (var item in cartItems)
            {
                var orderItem = new OrderItem
                {
                    OrderId = model.Id,
                    PartId = item.PartId,
                    Quantity = item.Quantity,
                    PriceAtPurchase = item.Price
                };
                _context.OrderItems.Add(orderItem);
            }

            // Purge cart item table spaces
            _context.CartItems.RemoveRange(cartItems);
            await _context.SaveChangesAsync();

            return RedirectToAction("WaitingForConfirmation", new { id = model.Id });
        }
        [HttpGet]
        public async Task<IActionResult> WaitingForConfirmation(int id)
        {
            var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == id);
            if (order == null) return NotFound();

            if (order.Status == "Accepted") return RedirectToAction("OrderAccepted", new { id = order.Id });
            if (order.Status == "Rejected") return RedirectToAction("OrderRejected", new { id = order.Id });

            return View(order);
        }

        [HttpGet]
        public async Task<IActionResult> CheckStatus(int id)
        {
            var order = await _context.Orders
                .Select(o => new { o.Id, o.Status })
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null) return Json(new { status = "NotFound" });
            return Json(new { status = order.Status });
        }

        public IActionResult OrderAccepted(int id)
        {
            ViewBag.OrderId = id;
            return View();
        }

        public IActionResult OrderRejected(int id)
        {
            ViewBag.OrderId = id;
            return View();
        }
    }
}