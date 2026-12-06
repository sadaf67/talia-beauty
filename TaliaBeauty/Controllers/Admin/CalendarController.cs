using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaliaBeauty.Booking;
using TaliaBeauty.Data;
using TaliaBeauty.Models;

namespace TaliaBeauty.Controllers.Admin;

/// <summary>تقویم روزانهٔ ستونی، ثبت نوبت حضوری/تلفنی و مدیریت مرخصی‌ها.</summary>
[Authorize(Roles = "Admin")]
[Route("Admin/[controller]/[action]/{id?}")]
public class CalendarController(AppDbContext db, SlotService slots, BookingService booking) : Controller
{
    public sealed class DayModel
    {
        public DateOnly Date { get; init; }
        public List<Practitioner> Practitioners { get; init; } = [];
        public List<Appointment> Appointments { get; init; } = [];
        public List<TimeOff> TimeOffs { get; init; } = [];
        public List<Service> Services { get; init; } = [];
    }

    public async Task<IActionResult> Index(DateOnly? date)
    {
        var d = date ?? TehranClock.Today;
        var start = TehranClock.At(d, 0);
        var model = new DayModel
        {
            Date = d,
            Practitioners = await db.Practitioners.AsNoTracking().Include(p => p.WorkingHours).Include(p => p.Services)
                .Where(p => p.IsActive).OrderBy(p => p.SortOrder).ToListAsync(),
            Appointments = await db.Appointments.AsNoTracking().Include(a => a.Service)
                .Where(a => a.StartAt >= start && a.StartAt < start.AddDays(1) && a.Status != AppointmentStatus.Cancelled).OrderBy(a => a.StartAt).ToListAsync(),
            TimeOffs = await db.TimeOffs.AsNoTracking().Where(t => t.DateFrom <= d && t.DateTo >= d).ToListAsync(),
            Services = await db.Services.AsNoTracking().Where(s => s.IsActive).OrderBy(s => s.SortOrder).ToListAsync()
        };
        return View("~/Views/Admin/Calendar/Index.cshtml", model);
    }

    /// <summary>ساعت‌های آزاد برای ثبت دستی (بدون محدودیت «حداقل فاصله تا اکنون»).</summary>
    [HttpGet]
    public async Task<IActionResult> Slots(int practitionerId, DateOnly date, int duration, int exclude = 0)
        => Json((await slots.FreeStartsAsync(practitionerId, date, Math.Clamp(duration, 5, 720), exclude, ignoreLead: true))
            .Select(m => new { minute = m, label = Jalali.Time(m) }));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int serviceId, int practitionerId, DateOnly date, int minute, string fullName, string phone, string? notes)
    {
        try
        {
            var a = await booking.CreateAsync(new BookingRequest(serviceId, practitionerId, date, minute, fullName ?? "", phone ?? "", null, notes, "fa"), source: "admin", ignoreLead: true);
            TempData["Ok"] = $"نوبت {a.TrackingCode} ثبت و پیامک تأیید ارسال شد";
        }
        catch (BookingException ex) { TempData["Error"] = ex.MessageFa; }
        return Redirect($"/Admin/Calendar/Index?date={date:yyyy-MM-dd}");
    }

    // ───── مرخصی و تعطیلی ─────
    public async Task<IActionResult> TimeOff()
    {
        ViewBag.Practitioners = await db.Practitioners.AsNoTracking().OrderBy(p => p.SortOrder).ToListAsync();
        var from = TehranClock.Today.AddDays(-30);
        var list = await db.TimeOffs.AsNoTracking().Include(t => t.Practitioner).Where(t => t.DateTo >= from).OrderBy(t => t.DateFrom).ToListAsync();
        return View("~/Views/Admin/Calendar/TimeOff.cshtml", list);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddTimeOff(int? practitionerId, DateOnly dateFrom, DateOnly? dateTo, TimeOnly? start, TimeOnly? end, string? reason)
    {
        var to = dateTo ?? dateFrom;
        if (to < dateFrom) { TempData["Error"] = "تاریخ پایان قبل از شروع است"; return Redirect("/Admin/Calendar/TimeOff"); }
        var partial = start is not null && end is not null && end > start;
        var t = new TimeOff
        {
            PractitionerId = practitionerId is > 0 ? practitionerId : null, DateFrom = dateFrom, DateTo = to,
            StartMinute = partial ? start!.Value.Hour * 60 + start.Value.Minute : null,
            EndMinute = partial ? end!.Value.Hour * 60 + end.Value.Minute : null,
            Reason = (reason ?? "").Trim() is var r && r.Length > 200 ? r[..200] : (reason ?? "").Trim()
        };
        db.TimeOffs.Add(t);
        await db.SaveChangesAsync();

        // نوبت‌های فعالی که در این بازه می‌افتند باید جابه‌جا یا لغو شوند
        var from = TehranClock.At(dateFrom, 0); var until = TehranClock.At(to, 0).AddDays(1);
        var conflicts = await db.Appointments.Where(a => a.StartAt >= from && a.StartAt < until
                && (a.Status == AppointmentStatus.Confirmed || a.Status == AppointmentStatus.Pending)
                && (t.PractitionerId == null || a.PractitionerId == t.PractitionerId)).ToListAsync();
        if (partial) conflicts = conflicts.Where(a => TehranClock.MinuteOfDay(a.StartAt!.Value) < t.EndMinute && TehranClock.MinuteOfDay(a.EndAt!.Value) > t.StartMinute).ToList();
        if (conflicts.Count > 0) TempData["Error"] = $"ثبت شد. توجه: {Jalali.Digits(conflicts.Count)} نوبت فعال در این بازه هست که باید از تقویم جابه‌جا یا لغو شود.";
        else TempData["Ok"] = "ثبت شد";
        return Redirect("/Admin/Calendar/TimeOff");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteTimeOff(int id)
    {
        var t = await db.TimeOffs.FindAsync(id);
        if (t != null) { db.TimeOffs.Remove(t); await db.SaveChangesAsync(); }
        return Redirect("/Admin/Calendar/TimeOff");
    }
}
