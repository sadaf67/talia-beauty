using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using TaliaBeauty.Booking;
using TaliaBeauty.Data;
using TaliaBeauty.Models;

namespace TaliaBeauty.Controllers;

/// <summary>رزرو آنلاین نوبت: انتخاب خدمت، پزشک، روز و ساعت خالی؛ پیگیری و لغو با کد پیگیری.</summary>
public class BookingController(AppDbContext db, SlotService slots, BookingService booking) : LocalizedController
{
    public sealed class BookingPageModel
    {
        public List<Service> Services { get; init; } = [];
        public List<Practitioner> Practitioners { get; init; } = [];
        public int? ServiceId { get; init; }
        public int? PractitionerId { get; init; }
        public BookingOptions Options { get; init; } = new();
    }

    public async Task<IActionResult> Index(int? serviceId, int? practitionerId)
    {
        var practitioners = await db.Practitioners.AsNoTracking().Include(p => p.Services).Include(p => p.WorkingHours)
            .Where(p => p.IsActive).OrderBy(p => p.SortOrder).ToListAsync();
        var bookable = practitioners.SelectMany(p => p.Services.Select(s => s.ServiceId)).ToHashSet();
        var services = await db.Services.AsNoTracking().Where(s => s.IsActive).OrderBy(s => s.SortOrder).ToListAsync();
        return View(new BookingPageModel
        {
            Services = services.Where(s => bookable.Contains(s.Id)).ToList(),
            Practitioners = practitioners,
            ServiceId = serviceId,
            PractitionerId = practitionerId,
            Options = slots.Options
        });
    }

    [HttpGet]
    public async Task<IActionResult> Days(int serviceId, int practitionerId = 0)
    {
        var today = TehranClock.Today;
        var days = await slots.DaysAsync(serviceId, practitionerId);
        return Json(days.Select(d => new
        {
            date = d.Date.ToString("yyyy-MM-dd"),
            weekday = d.Date == today ? (IsEn ? "Today" : "امروز") : Jalali.Weekday(d.Date, IsEn),
            day = IsEn ? d.Date.Day.ToString() : Jalali.Digits(Jalali.Parts(d.Date).Day),
            month = IsEn ? d.Date.ToString("MMM", System.Globalization.CultureInfo.InvariantCulture) : Jalali.MonthName(d.Date),
            full = Jalali.Date(d.Date, IsEn),
            d.Count, d.Closed
        }));
    }

    [HttpGet]
    public async Task<IActionResult> Slots(int serviceId, DateOnly date, int practitionerId = 0)
    {
        var list = await slots.SlotsAsync(serviceId, practitionerId, date);
        return Json(list.Select(s => new { minute = s.Minute, label = Jalali.Time(s.Minute, IsEn), practitioners = s.PractitionerIds }));
    }

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("public-form")]
    public async Task<IActionResult> Create(int serviceId, int practitionerId, DateOnly date, int minute, string fullName, string phone, string? email, string? notes, bool consent)
    {
        try
        {
            if (!consent) throw new BookingException("لطفاً قوانین نوبت‌دهی را بپذیرید", "Please accept the booking policy");
            var appt = await booking.CreateAsync(new BookingRequest(serviceId, practitionerId, date, minute, fullName ?? "", phone ?? "",
                email?.Length > 200 ? email[..200] : email, notes?.Length > 1000 ? notes[..1000] : notes, Lang));
            TempData["BookedCode"] = appt.TrackingCode;
            return RedirectToAction(nameof(Done), new { code = appt.TrackingCode, lang = Lang });
        }
        catch (BookingException ex)
        {
            TempData["BookingError"] = ex.For(IsEn);
            return RedirectToAction(nameof(Index), new { serviceId, practitionerId = practitionerId == 0 ? (int?)null : practitionerId, lang = Lang });
        }
    }

    public async Task<IActionResult> Done(string code)
    {
        // صفحهٔ رسید فقط بلافاصله پس از ثبت؛ بعداً از «پیگیری نوبت» با شماره موبایل
        if (!string.Equals(TempData["BookedCode"] as string, code, StringComparison.Ordinal))
            return RedirectToAction(nameof(Track), new { code, lang = Lang });
        var appt = await Load(code);
        return appt == null ? RedirectToAction(nameof(Index)) : View("Receipt", appt);
    }

    [HttpGet]
    public IActionResult Track(string? code) => View(model: code);

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("booking-lookup")]
    public async Task<IActionResult> Track(string code, string phone)
    {
        var appt = await Find(code, phone);
        if (appt == null)
        {
            ViewBag.Error = IsEn ? "No appointment matches this code and phone number." : "نوبتی با این کد و شماره موبایل پیدا نشد.";
            return View(model: code);
        }
        ViewBag.Phone = Codes.NormalizePhone(phone);
        return View("Receipt", appt);
    }

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("booking-lookup")]
    public async Task<IActionResult> Cancel(string code, string phone)
    {
        var appt = await Find(code, phone);
        if (appt == null) return RedirectToAction(nameof(Track), new { lang = Lang });
        try
        {
            await booking.CancelAsync(appt, "", byClinic: false);
            ViewBag.Message = IsEn ? "Your appointment was cancelled." : "نوبت شما لغو شد.";
        }
        catch (BookingException ex) { ViewBag.Error = ex.For(IsEn); }
        ViewBag.Phone = Codes.NormalizePhone(phone);
        return View("Receipt", appt);
    }

    private async Task<Appointment?> Find(string? code, string? phone)
    {
        var p = Codes.NormalizePhone(phone);
        code = (code ?? "").Trim().ToUpperInvariant();
        if (p == "" || code.Length is < 6 or > 12) return null;
        var appt = await Load(code);
        return appt?.Phone == p ? appt : null;
    }

    private Task<Appointment?> Load(string code) =>
        db.Appointments.Include(a => a.Service).Include(a => a.Practitioner).FirstOrDefaultAsync(a => a.TrackingCode == code);
}
