using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaliaBeauty.Booking;
using TaliaBeauty.Data;
using TaliaBeauty.Models;

namespace TaliaBeauty.Controllers.Admin;

[Authorize(Roles = "Admin")]
[Route("Admin/[controller]/[action]/{id?}")]
public class PractitionersController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var list = await db.Practitioners.AsNoTracking().Include(p => p.Services).ThenInclude(s => s.Service).Include(p => p.WorkingHours)
            .OrderBy(p => p.SortOrder).ThenBy(p => p.Id).ToListAsync();
        return View("~/Views/Admin/Practitioners/Index.cshtml", list);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        var p = id is null ? new Practitioner() : await db.Practitioners.AsNoTracking().Include(x => x.Services).Include(x => x.WorkingHours).FirstOrDefaultAsync(x => x.Id == id);
        if (p == null) return NotFound();
        ViewBag.Services = await db.Services.AsNoTracking().OrderBy(s => s.SortOrder).ToListAsync();
        return View("~/Views/Admin/Practitioners/Edit.cshtml", p);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(int id, IFormCollection form)
    {
        var p = id == 0 ? new Practitioner() : await db.Practitioners.Include(x => x.Services).Include(x => x.WorkingHours).FirstOrDefaultAsync(x => x.Id == id);
        if (p == null) return NotFound();
        string F(string k, int max) => (form[k].ToString() ?? "").Trim() is var s && s.Length > max ? s[..max] : s.Trim();

        p.NameFa = F("NameFa", 120); p.NameEn = F("NameEn", 120);
        p.TitleFa = F("TitleFa", 160); p.TitleEn = F("TitleEn", 160);
        p.BioFa = F("BioFa", 1200); p.BioEn = F("BioEn", 1200);
        p.Color = Regex.IsMatch(F("Color", 9), "^#[0-9a-fA-F]{6}$") ? F("Color", 9) : "#24534b";
        p.SortOrder = int.TryParse(form["SortOrder"], out var so) ? so : 0;
        p.IsActive = form["IsActive"].Contains("true");

        var errors = new List<string>();
        if (p.NameFa.Length < 2 || p.NameEn.Length < 2) errors.Add("نام فارسی و انگلیسی الزامی است");

        var hours = new List<WorkingHour>();
        for (var d = 0; d < 7; d++)
        {
            if (!form[$"on{d}"].Contains("true")) continue;
            int? M(string k) => TimeOnly.TryParse(form[k], out var t) ? t.Hour * 60 + t.Minute : null;
            var s = M($"start{d}"); var e = M($"end{d}"); var bs = M($"bs{d}"); var be = M($"be{d}");
            if (s is null || e is null || e <= s) { errors.Add($"ساعت شروع/پایان {Jalali.WeekdaysFa[d]} درست نیست"); continue; }
            var hasBreak = bs is not null && be is not null && be > bs && bs >= s && be <= e;
            hours.Add(new WorkingHour { Weekday = d, StartMinute = s.Value, EndMinute = e.Value, BreakStartMinute = hasBreak ? bs : null, BreakEndMinute = hasBreak ? be : null });
        }
        var serviceIds = form["services"].Select(v => int.TryParse(v, out var x) ? x : 0).Where(x => x > 0).Distinct().ToList();
        var validServiceIds = await db.Services.Where(s => serviceIds.Contains(s.Id)).Select(s => s.Id).ToListAsync();

        if (errors.Count > 0)
        {
            TempData["Error"] = string.Join(" · ", errors);
            return Redirect(id == 0 ? "/Admin/Practitioners/Edit" : $"/Admin/Practitioners/Edit/{id}");
        }

        if (id == 0) db.Practitioners.Add(p);
        // به‌روزرسانی درجا (کلید ترکیبی: حذف و افزودن هم‌کلید در یک تراکنش تداخل می‌دهد)
        foreach (var old in p.WorkingHours.Where(w => hours.All(h => h.Weekday != w.Weekday)).ToList()) p.WorkingHours.Remove(old);
        foreach (var h in hours)
        {
            var cur = p.WorkingHours.FirstOrDefault(w => w.Weekday == h.Weekday);
            if (cur == null) p.WorkingHours.Add(h);
            else { cur.StartMinute = h.StartMinute; cur.EndMinute = h.EndMinute; cur.BreakStartMinute = h.BreakStartMinute; cur.BreakEndMinute = h.BreakEndMinute; }
        }
        foreach (var old in p.Services.Where(s => !validServiceIds.Contains(s.ServiceId)).ToList()) p.Services.Remove(old);
        foreach (var sid in validServiceIds.Where(sid => p.Services.All(s => s.ServiceId != sid))) p.Services.Add(new PractitionerService { ServiceId = sid });
        await db.SaveChangesAsync();
        TempData["Ok"] = "ذخیره شد";
        return Redirect("/Admin/Practitioners/Index");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var p = await db.Practitioners.FindAsync(id);
        if (p != null)
        {
            // کسی که سابقهٔ نوبت دارد فقط غیرفعال می‌شود
            if (await db.Appointments.AnyAsync(a => a.PractitionerId == id)) p.IsActive = false;
            else db.Practitioners.Remove(p);
            await db.SaveChangesAsync();
        }
        return Redirect("/Admin/Practitioners/Index");
    }
}
