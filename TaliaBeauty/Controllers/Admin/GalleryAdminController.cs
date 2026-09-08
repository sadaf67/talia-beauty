using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaliaBeauty.Data;
using TaliaBeauty.Models;
using TaliaBeauty.Models.ViewModels;

namespace TaliaBeauty.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    [Route("Admin/Gallery/[action]")]
    public class GalleryAdminController : Controller
    {
        private const long MaxImageBytes = 5 * 1024 * 1024;
        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _env;

        public GalleryAdminController(AppDbContext db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        public async Task<IActionResult> Index()
            => View("~/Views/Admin/Gallery/Index.cshtml", await _db.GalleryItems.OrderBy(g => g.SortOrder).ToListAsync());

        public IActionResult Create() => View("~/Views/Admin/Gallery/Create.cshtml", new GalleryFormViewModel());

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(GalleryFormViewModel model, IFormFile? imageFile)
        {
            if (imageFile == null || imageFile.Length == 0)
                ModelState.AddModelError("imageFile", "لطفاً یک تصویر انتخاب کنید");
            else if (imageFile.Length > MaxImageBytes)
                ModelState.AddModelError("imageFile", "حجم تصویر نباید بیشتر از ۵ مگابایت باشد");

            string? savedPath = null;
            if (ModelState.IsValid && imageFile != null)
            {
                var extension = await DetectImageExtensionAsync(imageFile);
                if (extension == null)
                {
                    ModelState.AddModelError("imageFile", "فقط تصویر JPEG، PNG یا WebP معتبر قابل‌قبول است");
                    return View("~/Views/Admin/Gallery/Create.cshtml", model);
                }

                var uploads = Path.Combine(_env.WebRootPath, "uploads", "gallery");
                Directory.CreateDirectory(uploads);
                var fileName = $"{Guid.NewGuid():N}{extension}";
                savedPath = Path.Combine(uploads, fileName);
                await using var stream = new FileStream(savedPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                await imageFile.CopyToAsync(stream);
            }

            if (ModelState.IsValid && savedPath != null)
            {
                try
                {
                    _db.GalleryItems.Add(new GalleryItem
                    {
                        ImagePath = "/uploads/gallery/" + Path.GetFileName(savedPath),
                        CaptionFa = model.CaptionFa.Trim(),
                        CaptionEn = model.CaptionEn.Trim(),
                        Category = string.IsNullOrWhiteSpace(model.Category) ? null : model.Category.Trim(),
                        SortOrder = model.SortOrder,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    });
                    await _db.SaveChangesAsync();
                }
                catch
                {
                    if (savedPath != null && System.IO.File.Exists(savedPath)) System.IO.File.Delete(savedPath);
                    throw;
                }
                return Redirect("/Admin/Gallery/Index");
            }

            return View("~/Views/Admin/Gallery/Create.cshtml", model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _db.GalleryItems.FindAsync(id);
            if (item != null)
            {
                _db.GalleryItems.Remove(item);
                await _db.SaveChangesAsync();

                var relativePath = item.ImagePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
                var fullPath = Path.GetFullPath(Path.Combine(_env.WebRootPath, relativePath));
                var galleryRoot = Path.GetFullPath(Path.Combine(_env.WebRootPath, "uploads", "gallery")) + Path.DirectorySeparatorChar;
                if (fullPath.StartsWith(galleryRoot, StringComparison.OrdinalIgnoreCase) && System.IO.File.Exists(fullPath))
                    System.IO.File.Delete(fullPath);
            }
            return Redirect("/Admin/Gallery/Index");
        }

        private static async Task<string?> DetectImageExtensionAsync(IFormFile file)
        {
            var header = new byte[12];
            await using var stream = file.OpenReadStream();
            var read = await stream.ReadAsync(header.AsMemory(0, header.Length));
            if (read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF) return ".jpg";
            if (read >= 8 && header.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) return ".png";
            if (read >= 12 && System.Text.Encoding.ASCII.GetString(header, 0, 4) == "RIFF" && System.Text.Encoding.ASCII.GetString(header, 8, 4) == "WEBP") return ".webp";
            return null;
        }
    }
}
