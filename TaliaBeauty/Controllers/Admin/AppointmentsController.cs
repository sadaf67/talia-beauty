using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaliaBeauty.Booking;
using TaliaBeauty.Data;
using TaliaBeauty.Models;

namespace TaliaBeauty.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    [Route("Admin/[controller]/[action]/{id?}")]
    public class AppointmentsController : Controller
    {
        private readonly AppDbContext _db;
        private readonly BookingService _booking;
        public AppointmentsController(AppDbContext db, BookingService booking) { _db = db; _booking = booking; }

        /// <summary>filter: upcoming (پیش‌رو) | past | requests (درخواست‌های قدیمی بدون ساعت) | all</summary>
        public async Task<IActionResult> Index(string filter = "upcoming", string? q = null)
        {
            var query = _db.Appointments.Include(a => a.Service).Include(a => a.Practitioner).AsQueryable();
            var now = TehranClock.Now.Date;
            query = filter switch
            {
                "past" => query.Where(a => a.StartAt != null && a.StartAt < now),
                "requests" => query.Where(a => a.StartAt == null),
                "all" => query,
                _ => query.Where(a => a.StartAt != null && a.StartAt >= now)
            };
            if (!string.IsNullOrWhiteSpace(q))
            {
                var t = q.Trim();
                query = query.Where(a => a.FullName.Contains(t) || a.Phone.Contains(t) || a.TrackingCode == t.ToUpper());
            }
            query = filter == "upcoming" ? query.OrderBy(a => a.StartAt) : query.OrderByDescending(a => a.StartAt ?? a.CreatedAt);
            ViewBag.Filter = filter; ViewBag.Q = q;
            return View("~/Views/Admin/Appointments/Index.cshtml", await query.Take(300).ToListAsync());
        }

        public async Task<IActionResult> Details(int id)
        {
            var a = await _db.Appointments.Include(x => x.Service).Include(x => x.Practitioner).FirstOrDefaultAsync(x => x.Id == id);
            if (a == null) return NotFound();
            ViewBag.Practitioners = await _db.Practitioners.AsNoTracking().Include(p => p.Services).Where(p => p.IsActive).OrderBy(p => p.SortOrder).ToListAsync();
            ViewBag.History = await _db.Appointments.AsNoTracking().Include(x => x.Service)
                .Where(x => x.Phone == a.Phone && x.Id != a.Id).OrderByDescending(x => x.StartAt ?? x.CreatedAt).Take(10).ToListAsync();
            return View("~/Views/Admin/Appointments/Details.cshtml", a);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, AppointmentStatus status, string? returnUrl)
        {
            if (!Enum.IsDefined(status)) return BadRequest();
            var item = await _db.Appointments.FindAsync(id);
            if (item != null && item.Status != status)
            {
                var wasPending = item.Status == AppointmentStatus.Pending;
                if (status == AppointmentStatus.Cancelled && item.IsScheduled)
                {
                    try { await _booking.CancelAsync(item, "لغو توسط کلینیک", byClinic: true); }
                    catch (BookingException ex) { TempData["Error"] = ex.MessageFa; }
                }
                else
                {
                    item.Status = status;
                    await _db.SaveChangesAsync();
                    if (wasPending && status == AppointmentStatus.Confirmed) await _booking.NotifyAsync(item, "confirmed");
                }
            }
            return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/Admin/Appointments/Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reschedule(int id, int practitionerId, DateOnly date, int minute)
        {
            var a = await _db.Appointments.FindAsync(id);
            if (a == null) return NotFound();
            try { await _booking.RescheduleAsync(a, practitionerId, date, minute); TempData["Ok"] = "نوبت جابه‌جا شد و به مراجع پیامک رفت"; }
            catch (BookingException ex) { TempData["Error"] = ex.MessageFa; }
            return Redirect($"/Admin/Appointments/Details/{id}");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Note(int id, string? adminNote)
        {
            var a = await _db.Appointments.FindAsync(id);
            if (a == null) return NotFound();
            a.AdminNote = string.IsNullOrWhiteSpace(adminNote) ? null : adminNote.Trim()[..Math.Min(adminNote.Trim().Length, 1000)];
            await _db.SaveChangesAsync();
            TempData["Ok"] = "یادداشت ذخیره شد";
            return Redirect($"/Admin/Appointments/Details/{id}");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remind(int id)
        {
            var a = await _db.Appointments.FindAsync(id);
            if (a == null) return NotFound();
            await _booking.NotifyAsync(a, "reminder");
            TempData["Ok"] = "پیامک یادآوری ارسال شد";
            return Redirect($"/Admin/Appointments/Details/{id}");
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
