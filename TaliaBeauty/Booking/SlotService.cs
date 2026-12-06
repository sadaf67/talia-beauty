using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TaliaBeauty.Data;
using TaliaBeauty.Models;

namespace TaliaBeauty.Booking;

public sealed record DayAvailability(DateOnly Date, int Count, bool Closed);
public sealed record SlotOption(int Minute, List<int> PractitionerIds);

/// <summary>محاسبهٔ ساعت‌های خالی بر اساس شیفت، استراحت، مرخصی و نوبت‌های فعال.</summary>
public sealed class SlotService(AppDbContext db, IOptions<BookingOptions> options)
{
    private readonly BookingOptions _opt = options.Value;
    public BookingOptions Options => _opt;

    public static readonly AppointmentStatus[] Blocking = [AppointmentStatus.Pending, AppointmentStatus.Confirmed, AppointmentStatus.Completed];

    public Task<List<int>> EligiblePractitionersAsync(int serviceId, int practitionerId = 0) =>
        db.PractitionerServices.AsNoTracking()
            .Where(x => x.ServiceId == serviceId && x.Practitioner!.IsActive && (practitionerId == 0 || x.PractitionerId == practitionerId))
            .OrderBy(x => x.Practitioner!.SortOrder).ThenBy(x => x.PractitionerId)
            .Select(x => x.PractitionerId).ToListAsync();

    /// <summary>ساعت‌های شروع آزاد یک نفر در یک روز.</summary>
    public async Task<List<int>> FreeStartsAsync(int practitionerId, DateOnly date, int duration, int excludeAppointmentId = 0, bool ignoreLead = false)
    {
        var today = TehranClock.Today;
        if (!ignoreLead && (date < today || date > today.AddDays(_opt.MaxDaysAhead))) return [];
        var weekday = TehranClock.PersianWeekday(date);
        var wh = await db.WorkingHours.AsNoTracking().FirstOrDefaultAsync(w => w.PractitionerId == practitionerId && w.Weekday == weekday);
        if (wh == null) return [];

        var taken = new List<(int S, int E)>();
        if (wh.BreakStartMinute is int bs && wh.BreakEndMinute is int be && be > bs) taken.Add((bs, be));

        var offs = await db.TimeOffs.AsNoTracking()
            .Where(t => (t.PractitionerId == practitionerId || t.PractitionerId == null) && t.DateFrom <= date && t.DateTo >= date).ToListAsync();
        foreach (var t in offs)
        {
            if (t.StartMinute is null || t.EndMinute is null) return []; // کل روز
            taken.Add((t.StartMinute.Value, t.EndMinute.Value));
        }

        var dayStart = TehranClock.At(date, 0);
        var dayEnd = dayStart.AddDays(1);
        var appts = await db.Appointments.AsNoTracking()
            .Where(a => a.PractitionerId == practitionerId && a.Id != excludeAppointmentId && a.StartAt >= dayStart && a.StartAt < dayEnd && Blocking.Contains(a.Status))
            .Select(a => new { a.StartAt, a.EndAt }).ToListAsync();
        taken.AddRange(appts.Select(a => (TehranClock.MinuteOfDay(a.StartAt!.Value), TehranClock.MinuteOfDay(a.EndAt!.Value) == 0 ? 1440 : TehranClock.MinuteOfDay(a.EndAt!.Value))));

        var minStart = !ignoreLead && date == today ? TehranClock.MinuteOfDay(TehranClock.Now) + _opt.LeadMinutes : 0;
        var step = Math.Clamp(_opt.SlotStepMinutes, 5, 60);
        var result = new List<int>();
        for (var t = wh.StartMinute; t + duration <= wh.EndMinute; t += step)
        {
            if (t < minStart) continue;
            if (taken.Any(r => t < r.E && t + duration > r.S)) continue;
            result.Add(t);
        }
        return result;
    }

    public async Task<List<SlotOption>> SlotsAsync(int serviceId, int practitionerId, DateOnly date)
    {
        var service = await db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive);
        if (service == null) return [];
        var map = new SortedDictionary<int, List<int>>();
        foreach (var pid in await EligiblePractitionersAsync(serviceId, practitionerId))
            foreach (var t in await FreeStartsAsync(pid, date, service.DurationMinutes))
            {
                if (!map.TryGetValue(t, out var list)) map[t] = list = [];
                list.Add(pid);
            }
        return map.Select(kv => new SlotOption(kv.Key, kv.Value)).ToList();
    }

    public async Task<List<DayAvailability>> DaysAsync(int serviceId, int practitionerId)
    {
        var service = await db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive);
        var pids = service == null ? [] : await EligiblePractitionersAsync(serviceId, practitionerId);
        var openWeekdays = await db.WorkingHours.AsNoTracking().Where(w => w.Practitioner!.IsActive).Select(w => w.Weekday).Distinct().ToListAsync();
        var today = TehranClock.Today;
        var clinicClosed = await db.TimeOffs.AsNoTracking().Where(t => t.PractitionerId == null && t.StartMinute == null && t.DateTo >= today).ToListAsync();
        var result = new List<DayAvailability>();
        for (var i = 0; i <= _opt.MaxDaysAhead; i++)
        {
            var d = today.AddDays(i);
            var closed = !openWeekdays.Contains(TehranClock.PersianWeekday(d)) || clinicClosed.Any(t => t.DateFrom <= d && t.DateTo >= d);
            var count = 0;
            if (!closed && service != null)
                foreach (var pid in pids) count += (await FreeStartsAsync(pid, d, service.DurationMinutes)).Count;
            result.Add(new DayAvailability(d, count, closed));
        }
        return result;
    }

    /// <summary>برای «فرقی نمی‌کند»: کسی که آن روز سبک‌ترین برنامه را دارد.</summary>
    public async Task<int> PickLeastBusyAsync(IEnumerable<int> candidates, DateOnly date)
    {
        var dayStart = TehranClock.At(date, 0);
        var dayEnd = dayStart.AddDays(1);
        var loads = await db.Appointments.AsNoTracking()
            .Where(a => a.PractitionerId != null && a.StartAt >= dayStart && a.StartAt < dayEnd && Blocking.Contains(a.Status))
            .GroupBy(a => a.PractitionerId!.Value).Select(g => new { Id = g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Id, x => x.N);
        return candidates.OrderBy(id => loads.GetValueOrDefault(id)).First();
    }
}
