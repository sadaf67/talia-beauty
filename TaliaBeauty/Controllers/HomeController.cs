using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using TaliaBeauty.Data;
using TaliaBeauty.Models;
using TaliaBeauty.Models.ViewModels;

namespace TaliaBeauty.Controllers
{
    public class HomeController : LocalizedController
    {
        private readonly AppDbContext _db;

        public HomeController(AppDbContext db)
        {
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            var model = new HomePageViewModel
            {
                Services = await _db.Services.AsNoTracking().Where(s => s.IsActive).OrderBy(s => s.SortOrder).Take(6).ToListAsync(),
                Testimonials = await _db.Testimonials.AsNoTracking().Where(t => t.IsActive).OrderByDescending(t => t.CreatedAt).Take(4).ToListAsync(),
                Gallery = await _db.GalleryItems.AsNoTracking().Where(g => g.IsActive).OrderBy(g => g.SortOrder).Take(6).ToListAsync()
            };
            return View(model);
        }

        public async Task<IActionResult> Services()
        {
            var services = await _db.Services.AsNoTracking().Where(s => s.IsActive).OrderBy(s => s.SortOrder).ToListAsync();
            return View(services);
        }

        public async Task<IActionResult> Gallery()
        {
            var items = await _db.GalleryItems.AsNoTracking().Where(g => g.IsActive).OrderBy(g => g.SortOrder).ToListAsync();
            return View(items);
        }

        // فرم قدیمی «درخواست نوبت» جای خود را به رزرو آنلاین زمان‌دار داده است
        public IActionResult Appointment(int? serviceId = null)
            => RedirectToAction("Index", "Booking", new { serviceId, lang = Lang });

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("public-form")]
        public async Task<IActionResult> Appointment(AppointmentRequestViewModel model)
        {
            if (model.ServiceId.HasValue && !await _db.Services.AnyAsync(s => s.Id == model.ServiceId && s.IsActive))
                ModelState.AddModelError(nameof(model.ServiceId), "خدمت انتخاب‌شده معتبر نیست");

            if (ModelState.IsValid)
            {
                var appointment = new Appointment
                {
                    FullName = model.FullName.Trim(),
                    Phone = AppointmentRequestViewModel.NormalizeDigits(model.Phone).Replace(" ", "").Replace("-", ""),
                    Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim(),
                    ServiceId = model.ServiceId,
                    PreferredDate = model.PreferredDate!.Value.Date,
                    Notes = string.IsNullOrWhiteSpace(model.Notes) ? null : model.Notes.Trim(),
                    Status = AppointmentStatus.Pending,
                    CreatedAt = DateTime.UtcNow
                };
                _db.Appointments.Add(appointment);
                await _db.SaveChangesAsync();
                TempData["Success"] = "true";
                return RedirectToAction(nameof(Appointment), new { lang = ViewBag.Lang });
            }
            await LoadServicesAsync();
            return View(model);
        }

        public IActionResult About() => View();
        public IActionResult Contact() => View();

        private async Task LoadServicesAsync()
        {
            ViewBag.Services = await _db.Services.AsNoTracking()
                .Where(s => s.IsActive)
                .OrderBy(s => s.SortOrder)
                .ToListAsync();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
