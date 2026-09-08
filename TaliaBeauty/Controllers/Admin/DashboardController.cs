using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaliaBeauty.Data;
using TaliaBeauty.Models;

namespace TaliaBeauty.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    [Route("Admin/[controller]/[action]")]
    public class DashboardController : Controller
    {
        private readonly AppDbContext _db;
        public DashboardController(AppDbContext db) { _db = db; }

        public async Task<IActionResult> Index()
        {
            ViewBag.TotalAppointments = await _db.Appointments.CountAsync();
            ViewBag.PendingAppointments = await _db.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending);
            ViewBag.TotalServices = await _db.Services.CountAsync();
            ViewBag.TotalGallery = await _db.GalleryItems.CountAsync();
            ViewBag.RecentAppointments = await _db.Appointments.Include(a => a.Service)
                .OrderByDescending(a => a.CreatedAt).Take(5).ToListAsync();
            return View("~/Views/Admin/Dashboard/Index.cshtml");
        }
    }
}
