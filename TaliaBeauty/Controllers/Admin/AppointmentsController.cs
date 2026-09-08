using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaliaBeauty.Data;
using TaliaBeauty.Models;

namespace TaliaBeauty.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    [Route("Admin/[controller]/[action]")]
    public class AppointmentsController : Controller
    {
        private readonly AppDbContext _db;
        public AppointmentsController(AppDbContext db) { _db = db; }

        public async Task<IActionResult> Index()
        {
            var list = await _db.Appointments.Include(a => a.Service)
                .OrderByDescending(a => a.CreatedAt).ToListAsync();
            return View("~/Views/Admin/Appointments/Index.cshtml", list);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, AppointmentStatus status)
        {
            if (!Enum.IsDefined(status)) return BadRequest();
            var item = await _db.Appointments.FindAsync(id);
            if (item != null)
            {
                item.Status = status;
                await _db.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _db.Appointments.FindAsync(id);
            if (item != null)
            {
                _db.Appointments.Remove(item);
                await _db.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
