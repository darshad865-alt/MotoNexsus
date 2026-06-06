using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MotoNexus.Data;
using MotoNexus.Models;
using Microsoft.AspNetCore.Hosting;

namespace MotoNexus.Controllers
{
    public class ForumController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _hostEnvironment;

        public ForumController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IWebHostEnvironment hostEnvironment)
        {
            _context = context;
            _userManager = userManager;
            _hostEnvironment = hostEnvironment;
        }

        public async Task<IActionResult> Forum(string searchString)
        {
            var posts = _context.ForumPosts
                .Include(p => p.User)
                .Include(p => p.Comments)
                .Include(p => p.MediaAttachments)
                .AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                // Updated to search both Title and Content
                posts = posts.Where(p => p.Title.Contains(searchString) || p.Content.Contains(searchString));
            }

            return View(await posts.OrderByDescending(p => p.PostedAt).ToListAsync());
        }

        public async Task<IActionResult> Details(int id)
        {
            var post = await _context.ForumPosts
                .Include(p => p.User)
                .Include(p => p.MediaAttachments)
                .Include(p => p.Comments)
                    .ThenInclude(c => c.User)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (post == null) return NotFound();

            return View(post);
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> CreatePost(string title, string content, List<IFormFile> files)
        {
            var userId = _userManager.GetUserId(User);
            var newPost = new ForumPost
            {
                UserId = userId,
                Title = title, // Mapping the new title property
                Content = content,
                PostedAt = DateTime.Now,
                Likes = 0,
                MediaAttachments = new List<PostMedia>()
            };

            if (files != null && files.Count > 0)
            {
                string uploadsFolder = Path.Combine(_hostEnvironment.WebRootPath, "uploads/forum");
                if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                foreach (var file in files)
                {
                    string uniqueFileName = Guid.NewGuid().ToString() + "_" + file.FileName;
                    string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await file.CopyToAsync(fileStream);
                    }

                    var ext = Path.GetExtension(file.FileName).ToLower();
                    MediaType type = MediaType.Image;
                    if (ext == ".mp4" || ext == ".mov") type = MediaType.Video;
                    else if (ext == ".mp3" || ext == ".wav") type = MediaType.Audio;

                    newPost.MediaAttachments.Add(new PostMedia
                    {
                        Url = "/uploads/forum/" + uniqueFileName,
                        Type = type
                    });
                }
            }

            _context.ForumPosts.Add(newPost);
            await _context.SaveChangesAsync();
            return RedirectToAction("Forum");
        }

        [Authorize]
        [HttpPost]
        [Authorize]
        [HttpPost]
        public async Task<IActionResult> AddComment(int postId, string commentText, int? parentCommentId)
        {
            if (string.IsNullOrWhiteSpace(commentText)) return RedirectToAction("Details", new { id = postId });

            var comment = new ForumComment
            {
                PostId = postId,
                UserId = _userManager.GetUserId(User),
                Text = commentText,
                PostedAt = DateTime.Now,
                ParentCommentId = parentCommentId // Key fix for replies
            };

            _context.ForumComments.Add(comment);
            await _context.SaveChangesAsync();
            return RedirectToAction("Details", new { id = postId });
        }

        [HttpPost]
        public async Task<IActionResult> ToggleLike(int id)
        {
            var post = await _context.ForumPosts.FindAsync(id);
            if (post != null)
            {
                post.Likes++;
                await _context.SaveChangesAsync();
            }

            // This is the fix: It redirects back to the previous URL
            var returnUrl = Request.Headers["Referer"].ToString();
            if (!string.IsNullOrEmpty(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Forum");
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> DeletePost(int id)
        {
            var post = await _context.ForumPosts.Include(p => p.MediaAttachments).FirstOrDefaultAsync(p => p.Id == id);
            if (post == null) return NotFound();

            if (post.UserId == _userManager.GetUserId(User) || User.IsInRole("Admin"))
            {
                foreach (var media in post.MediaAttachments)
                {
                    var fullPath = Path.Combine(_hostEnvironment.WebRootPath, media.Url.TrimStart('/'));
                    if (System.IO.File.Exists(fullPath)) System.IO.File.Delete(fullPath);
                }

                _context.ForumPosts.Remove(post);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Forum");
        }
        [Authorize]
        [HttpPost]
        public async Task<IActionResult> DeleteComment(int id)
        {
            var comment = await _context.ForumComments.FindAsync(id);
            if (comment == null) return NotFound();

            var userId = _userManager.GetUserId(User);

            // Only the author or an admin can delete[cite: 1]
            if (comment.UserId == userId || User.IsInRole("Admin"))
            {
                _context.ForumComments.Remove(comment);
                await _context.SaveChangesAsync();
                return RedirectToAction("Details", new { id = comment.PostId });
            }

            return Forbid();
        }
    }
}