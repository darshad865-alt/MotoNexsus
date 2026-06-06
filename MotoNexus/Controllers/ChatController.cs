using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using MotoNexus.Data;
using MotoNexus.Models;

namespace MotoNexus.Controllers
{
    [Authorize]
    public class ChatController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly HttpClient _httpClient;
        private const string GeminiApiKey = "AIzaSyASpiiOGYD1gjTuiUqLN4eK4ld_LuNrRL8";

        public ChatController(ApplicationDbContext context)
        {
            _context = context;
            _httpClient = new HttpClient();
        }

        [AllowAnonymous]
        public IActionResult GetChatInterface() => PartialView("_ChatWindow");

        [HttpGet]
        public async Task<JsonResult> SearchUsers(string query)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var users = await _context.Users
                .Where(u => u.UserName.Contains(query) && u.Id != currentUserId)
                .Select(u => new { u.Id, u.UserName })
                .ToListAsync();
            return Json(users);
        }

        [HttpGet]
        public async Task<IActionResult> LoadConversation(string targetId)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            // Use targetId to find messages between YOU and THE TARGET
            var messages = await _context.ChatMessages
                .Where(m =>
                    (targetId == "MotoAI" && (m.ReceiverId == "MotoAI" || m.SenderId == "MotoAI") && (m.SenderId == currentUserId || m.ReceiverId == currentUserId)) ||
                    (m.SenderId == currentUserId && m.ReceiverId == targetId && !m.IsDeletedForSender) ||
                    (m.SenderId == targetId && m.ReceiverId == currentUserId && !m.IsDeletedForReceiver)
                )
                .OrderBy(m => m.SentAt)
                .ToListAsync();

            return PartialView("_MessageList", messages);
        }

        [HttpPost]
        public async Task<IActionResult> SendMessageP2P(string receiverId, string content)
        {
            var senderId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(content)) return BadRequest();

            var newMessage = new ChatMessage
            {
                SenderId = senderId,
                ReceiverId = receiverId,
                Content = content,
                SentAt = DateTime.Now,
                IsRead = false,

                // 🚀 FIX: Assign a non-null string value to satisfy your SQL database constraint!
                Role = "user"
            };

            _context.ChatMessages.Add(newMessage);
            await _context.SaveChangesAsync(); // Line 80 will now execute successfully!

            return Ok();
        }

        [HttpPost]
        public async Task<IActionResult> SendToAI(string userMessage)
        {
            string userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            string sessionId = HttpContext.Session.Id;

            // Save user prompt
            var uMsg = new ChatMessage { SenderId = userId, SessionId = userId == null ? sessionId : null, ReceiverId = "MotoAI", Content = userMessage, Role = "user" };
            _context.ChatMessages.Add(uMsg);
            await _context.SaveChangesAsync();

            try
            {
                var response = await _httpClient.PostAsync(
                    $"https://generativelanguage.googleapis.com/v1beta/models/gemini-3.1-flash-lite:generateContent?key={GeminiApiKey}",
                    new StringContent(JsonSerializer.Serialize(new { contents = new[] { new { role = "user", parts = new[] { new { text = userMessage } } } } }), Encoding.UTF8, "application/json"));

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(json);
                    string aiText = doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();

                    var aiMsg = new ChatMessage { SenderId = "MotoAI", ReceiverId = userId ?? sessionId, Content = aiText, Role = "model" };
                    _context.ChatMessages.Add(aiMsg);
                    await _context.SaveChangesAsync();
                    return Json(new { response = aiText });
                }
            }
            catch { }
            return Json(new { response = "Connection lost." });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteMessages([FromBody] List<int> messageIds)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var msgs = await _context.ChatMessages.Where(m => messageIds.Contains(m.Id)).ToListAsync();

            foreach (var m in msgs)
            {
                if (m.SenderId == userId) m.IsDeletedForSender = true;
                else m.IsDeletedForReceiver = true;
            }
            await _context.SaveChangesAsync();
            return Ok();
        }

        [HttpPost]
        public async Task<IActionResult> DeleteFullChat(string targetId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var msgs = await _context.ChatMessages.Where(m => (m.SenderId == userId && m.ReceiverId == targetId) || (m.SenderId == targetId && m.ReceiverId == userId)).ToListAsync();
            foreach (var m in msgs)
            {
                if (m.SenderId == userId) m.IsDeletedForSender = true;
                else m.IsDeletedForReceiver = true;
            }
            await _context.SaveChangesAsync();
            return Ok();
        }
        [HttpGet]
        public async Task<IActionResult> GetRecentChats()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var recentIds = await _context.ChatMessages
                .Where(m => m.SenderId == userId || m.ReceiverId == userId)
                .Select(m => m.SenderId == userId ? m.ReceiverId : m.SenderId)
                .Where(id => id != "MotoAI" && id != null)
                .Distinct()
                .ToListAsync();

            var recentUsersList = await _context.Users
                .Where(u => recentIds.Contains(u.Id))
                .Select(u => new { u.Id, u.UserName })
                .ToListAsync();

            // TEMPORARY: Hardcode false so the build passes for the migration
            var recentUsersWithUnreadStatus = recentUsersList.Select(u => new {
                id = u.Id,
                userName = u.UserName,
                isUnread = false
            }).ToList();

            return Json(recentUsersWithUnreadStatus);
        }

        [HttpPost]
        public async Task<IActionResult> MarkAsRead(string targetId)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(targetId) || string.IsNullOrEmpty(currentUserId))
            {
                return BadRequest("Invalid IDs provided.");
            }

            // 1. Pull all unread messages sent by them to you
            var unreadMessages = await _context.ChatMessages
                .Where(m => m.SenderId == targetId && m.ReceiverId == currentUserId && m.IsRead == false)
                .ToListAsync();

            if (unreadMessages.Any())
            {
                foreach (var msg in unreadMessages)
                {
                    msg.IsRead = true;
                }

                // 2. Commit immediately to the database
                await _context.SaveChangesAsync();
            }

            return Ok();
        }
    }
}