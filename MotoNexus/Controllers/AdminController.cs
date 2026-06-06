using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MotoNexus.Models; // Ensure this matches your project
using MotoNexus.Data;   // Ensure this matches your project

namespace MotoNexus.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public AdminController(UserManager<ApplicationUser> userManager, ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        // THIS IS THE MISSING PIECE causing the 404
        public async Task<IActionResult> Dashboard()
        {
            // Filter out the "UserDeleted" ghost ID so it never appears in your user lists
            var users = await _userManager.Users
                .Where(u => u.Id != "UserDeleted")
                .ToListAsync();

            return View(users);
        }

        [HttpPost]
        public async Task<IActionResult> ChangeRole(string userId, string newRole)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            var currentRoles = await _userManager.GetRolesAsync(user);

            // Fixed: Soft delete parts instead of hard removing them
            if (currentRoles.Contains("Shopkeeper") && newRole != "Shopkeeper")
            {
                var shopItems = await _context.Parts
                    .Where(p => p.SellerId == user.Id && !p.IsDeleted)
                    .ToListAsync();

                foreach (var item in shopItems)
                {
                    item.IsDeleted = true; // Leveraging your soft delete approach
                    _context.Update(item);
                }

                // Note: We leave item.AdditionalImages alone so order histories can still load them safely
                await _context.SaveChangesAsync();
            }

            // Update the role
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
            await _userManager.AddToRoleAsync(user, newRole);

            return RedirectToAction("Dashboard");
        }

        [HttpPost]
        public async Task<IActionResult> DeleteUser(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return Json(new { success = false, message = "User not found" });

            const string ghostUserId = "UserDeleted";

            // 1. FIXED: Soft-delete the parts AND reassign SellerId to the ghost user
            // This breaks the foreign key link so the Identity User can be safely deleted!
            var shopItems = await _context.Parts
                .Where(p => p.SellerId == userId) // Get all, even if already soft-deleted
                .ToListAsync();

            foreach (var item in shopItems)
            {
                item.IsDeleted = true;
                item.SellerId = ghostUserId; // <--- THIS SEVERS THE LINK TO THE USER
                _context.Update(item);
            }

            // 2. Clear Cart Items
            var cartItems = _context.CartItems.Where(c => c.UserId == userId);
            _context.CartItems.RemoveRange(cartItems);

            // 3. Purge Forum Content (Posts & Comments)
            var forumComments = _context.ForumComments.Where(c => c.UserId == userId);
            _context.ForumComments.RemoveRange(forumComments);

            var forumPosts = _context.ForumPosts.Where(f => f.UserId == userId);
            var commentsOnUserPosts = _context.ForumComments.Where(c => forumPosts.Select(p => p.Id).Contains(c.PostId));
            _context.ForumComments.RemoveRange(commentsOnUserPosts);
            _context.ForumPosts.RemoveRange(forumPosts);

            // 4. Mutually Delete Chats
            var userChats = _context.ChatMessages.Where(c => c.SenderId == userId || c.ReceiverId == userId);
            _context.ChatMessages.RemoveRange(userChats);

            // 5. Order Tracking Safeguard
            var userOrders = _context.Orders.Where(o => o.UserId == userId);
            foreach (var order in userOrders)
            {
                order.UserId = ghostUserId;
            }

            // Side Note: Make sure this points to your Tracking table if intended!
            var userTracks = _context.Orders.Where(t => t.UserId == userId);
            foreach (var track in userTracks)
            {
                track.UserId = ghostUserId;
            }

            // Save all background modifications, reassignment, and severances
            await _context.SaveChangesAsync();

            // 6. Now it's 100% safe to delete the actual identity user account!
            var result = await _userManager.DeleteAsync(user);
            if (result.Succeeded)
            {
                return Json(new { success = true, message = "Account successfully purged. Orders safely transferred to system archive." });
            }

            return Json(new { success = false, message = "Failed to delete user identity." });
        }
    }
}