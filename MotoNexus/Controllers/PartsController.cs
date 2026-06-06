using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MotoNexus.Data;
using MotoNexus.Models;

namespace MotoNexus.Controllers
{
    [Authorize(Roles = "Admin,Shopkeeper")]
    public class PartsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _hostEnvironment;

        public PartsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IWebHostEnvironment hostEnvironment)
        {
            _context = context;
            _userManager = userManager;
            _hostEnvironment = hostEnvironment;
        }

        // Modified Index to filter out deleted parts
        public async Task<IActionResult> Index()
        {
            return View(await _context.Parts
                .Where(p => !p.IsDeleted) // Filter
                .ToListAsync());
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [Authorize(Roles = "Shopkeeper")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Part part, IFormFile ImageFile, List<IFormFile> AdditionalImageFiles)
        {
            var userId = _userManager.GetUserId(User);
            part.SellerId = userId;

            var partsPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images/parts");
            var galleryPath = Path.Combine(partsPath, "gallery");

            if (!Directory.Exists(partsPath)) Directory.CreateDirectory(partsPath);
            if (!Directory.Exists(galleryPath)) Directory.CreateDirectory(galleryPath);

            if (ImageFile != null && ImageFile.Length > 0)
            {
                var fileName = Guid.NewGuid().ToString() + Path.GetExtension(ImageFile.FileName);
                var filePath = Path.Combine(partsPath, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await ImageFile.CopyToAsync(stream);
                }
                part.ImageUrl = "/images/parts/" + fileName;
            }

            ModelState.Remove("Seller");
            ModelState.Remove("SellerId");

            if (ModelState.IsValid)
            {
                _context.Add(part);
                await _context.SaveChangesAsync();

                if (AdditionalImageFiles != null && AdditionalImageFiles.Any())
                {
                    foreach (var file in AdditionalImageFiles)
                    {
                        var galleryFileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
                        var fullGalleryPath = Path.Combine(galleryPath, galleryFileName);

                        using (var stream = new FileStream(fullGalleryPath, FileMode.Create))
                        {
                            await file.CopyToAsync(stream);
                        }

                        _context.ProductImages.Add(new ProductImage
                        {
                            Url = "/images/parts/gallery/" + galleryFileName,
                            PartId = part.Id
                        });
                    }
                    await _context.SaveChangesAsync();
                }

                return RedirectToAction("Dashboard", "Shopkeeper");
            }

            return View(part);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var part = await _context.Parts
                .Include(p => p.AdditionalImages)
                .FirstOrDefaultAsync(m => m.Id == id && !m.IsDeleted); // Ensure can't edit deleted

            if (part == null) return NotFound();

            return View(part);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Category,Brand,Compatibility,Price,Description,StockQuantity,AvailableSizes,ImageUrl,SellerId,IsDeleted")] Part part, IFormFile? ImageFile, List<IFormFile>? AdditionalImageFiles)
        {
            if (id != part.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    if (ImageFile != null)
                    {
                        string fileName = Guid.NewGuid().ToString() + Path.GetExtension(ImageFile.FileName);
                        string path = Path.Combine(_hostEnvironment.WebRootPath, "img/Products", fileName);

                        using (var stream = new FileStream(path, FileMode.Create))
                        {
                            await ImageFile.CopyToAsync(stream);
                        }
                        part.ImageUrl = "/img/Products/" + fileName;
                    }

                    if (AdditionalImageFiles != null && AdditionalImageFiles.Count > 0)
                    {
                        foreach (var file in AdditionalImageFiles)
                        {
                            string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
                            string path = Path.Combine(_hostEnvironment.WebRootPath, "img/Products", fileName);

                            using (var stream = new FileStream(path, FileMode.Create))
                            {
                                await file.CopyToAsync(stream);
                            }
                            _context.ProductImages.Add(new ProductImage
                            {
                                Url = "/img/Products/" + fileName,
                                PartId = part.Id
                            });
                        }
                    }

                    _context.Update(part);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!PartExists(part.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction("Dashboard", "Shopkeeper");
            }
            return View(part);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var part = await _context.Parts
                .FirstOrDefaultAsync(m => m.Id == id && !m.IsDeleted);

            if (part == null) return NotFound();

            return View(part);
        }

        // UPDATED: Logic to Soft Delete instead of hard removing
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var part = await _context.Parts.FindAsync(id);

            if (part != null)
            {
                // We do NOT remove the image files here because the product
                // still exists for Order History views.

                part.IsDeleted = true; // Mark as deleted
                _context.Update(part);
                await _context.SaveChangesAsync();
            }

            if (User.IsInRole("Admin"))
            {
                return Json(new { success = true });
            }
            else
            {
                return RedirectToAction("Dashboard", "Shopkeeper");
            }
        }
        public async Task<IActionResult> Restore(int id)
        {
            var part = await _context.Parts.FindAsync(id);
            if (part != null)
            {
                part.IsDeleted = false; // Set back to active
                _context.Update(part);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Dashboard", "Shopkeeper");
        }

        private bool PartExists(int id)
        {
            return _context.Parts.Any(e => e.Id == id && !e.IsDeleted);
        }
    }
}