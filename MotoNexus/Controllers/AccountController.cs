using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MotoNexus.Data;
using MotoNexus.Models;

namespace MotoNexus.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ApplicationDbContext _context;

        public AccountController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, ApplicationDbContext context) // Inject context
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login");
            return View(user);
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> UpdateProfile(string fullName, string phoneNumber, string address)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "User not found" });

            user.FullName = fullName;
            user.PhoneNumber = phoneNumber;
            user.Address = address;

            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded)
            {
                return Json(new { success = true });
            }

            return Json(new { success = false, message = "Update failed" });
        }

        [HttpGet]
        public IActionResult Signup() => View();

        [HttpPost]
        public async Task<IActionResult> Signup(string username, string email, string password)
        {
            if (string.IsNullOrEmpty(username))
            {
                ViewBag.Error = "Full Name is required.";
                return View();
            }

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = username
            };

            var result = await _userManager.CreateAsync(user, password);
            if (result.Succeeded)
            {
                await _signInManager.SignInAsync(user, isPersistent: false);
                return RedirectToAction("Index", "Home");
            }

            ViewBag.Error = string.Join(", ", result.Errors.Select(e => e.Description));
            return View();
        }

        [HttpGet]
        public IActionResult Login() => View();

        [HttpPost]
        public async Task<IActionResult> Login(string email, string password)
        {
            var result = await _signInManager.PasswordSignInAsync(email, password, false, false);
            if (result.Succeeded) return RedirectToAction("Index", "Home");

            ViewBag.Error = "Invalid credentials. Please try again.";
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }
        [HttpGet]
        public async Task<IActionResult> GetUserPosts()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            // Fetch real posts from your ForumPosts table for this specific user
            var posts = await _context.ForumPosts
                .Where(p => p.UserId == userId)
                .OrderByDescending(p => p.PostedAt)
                .Select(p => new
                {
                    id = p.Id,
                    title = p.Title,
                    date = p.PostedAt.ToString("MMM dd, yyyy"),
                    likes = p.Likes
                })
                .ToListAsync();

            return Json(posts);
        }
        [HttpGet]
        [HttpGet]
        public async Task<IActionResult> UserProfile(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();

            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            // Prevent users from seeing their own "Public Profile" via this link (optional)
            if (id == _userManager.GetUserId(User)) return RedirectToAction("Profile");

            var roles = await _userManager.GetRolesAsync(user);
            ViewBag.UserRole = roles.FirstOrDefault() ?? "Rider";

            // Fetch their Forum Posts
            ViewBag.ForumPosts = await _context.ForumPosts
                .Where(p => p.UserId == id)
                .OrderByDescending(p => p.PostedAt)
                .ToListAsync();

            // Fetch Products if they are a Dealer[cite: 1]
            if (roles.Contains("Shopkeeper"))
            {
                ViewBag.Products = await _context.Parts
                    .Where(p => !p.IsDeleted)
                    .Where(p => p.SellerId == id)
                    .ToListAsync();
            }

            return View(user);
        }
        [Authorize]
        [HttpPost]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "User not found." });

            var result = await _userManager.ChangePasswordAsync(user, oldPassword, newPassword);
            if (result.Succeeded)
            {
                return Json(new { success = true, message = "Password updated successfully!" });
            }

            return Json(new { success = false, message = string.Join(" ", result.Errors.Select(e => e.Description)) });
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> UpdateEmail(string newEmail)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { success = false, message = "User not found." });

            // In a production app, you'd send a confirmation link, but for this ecosystem:
            var existingUser = await _userManager.FindByEmailAsync(newEmail);
            if (existingUser != null && existingUser.Id != user.Id)
                return Json(new { success = false, message = "Email is already taken." });

            user.Email = newEmail;
            user.UserName = newEmail; // Usually UserName matches Email in Identity
            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                return Json(new { success = true, message = "Email updated successfully!" });
            }
            return Json(new { success = false, message = "Error updating email." });
        }
        [HttpGet]
        public async Task<IActionResult> GetUserOrders()
        {
            var userId = _userManager.GetUserId(User);

            var orders = await _context.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Part) // Include the Part even if it is soft-deleted
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.OrderDate)
                .Select(o => new
                {
                    id = o.Id,
                    // Format date string for the JavaScript template
                    date = o.OrderDate.ToString("dd MMM yyyy"),
                    total = o.TotalAmount,
                    status = o.Status
                })
                .ToListAsync();

            return Json(orders);
        }
    }
}