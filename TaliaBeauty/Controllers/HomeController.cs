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
    public class HomeController : Controller
    {
        private readonly AppDbContext _db;

        public HomeController(AppDbContext db)
        {
            _db = db;
        }

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            var requested = context.HttpContext.Request.Query["lang"].ToString();
            var stored = context.HttpContext.Request.Cookies["talia-lang"];
            var lang = requested is "fa" or "en" ? requested : stored is "fa" or "en" ? stored : "fa";

            if (requested is "fa" or "en")
            {
                context.HttpContext.Response.Cookies.Append("talia-lang", lang, new CookieOptions
                {
                    HttpOnly = true,
                    IsEssential = true,
                    SameSite = SameSiteMode.Lax,
                    Secure = context.HttpContext.Request.IsHttps,
                    MaxAge = TimeSpan.FromDays(365)
                });
            }

            ViewBag.Lang = lang;
            base.OnActionExecuting(context);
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

        public async Task<IActionResult> Appointment(int? serviceId = null)
        {
            await LoadServicesAsync();
            return View(new AppointmentRequestViewModel
            {
                ServiceId = serviceId,
                PreferredDate = DateTime.Today.AddDays(1)
            });
        }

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
