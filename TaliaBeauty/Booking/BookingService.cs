using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TaliaBeauty.Data;
using TaliaBeauty.Models;

namespace TaliaBeauty.Booking;

public sealed class BookingException(string fa, string en) : Exception(fa)
{
    public string MessageFa { get; } = fa;
    public string MessageEn { get; } = en;
    public string For(bool en) => en ? MessageEn : MessageFa;
}

public sealed record BookingRequest(int ServiceId, int PractitionerId, DateOnly Date, int Minute, string FullName, string Phone, string? Email, string? Notes, string Lang);

/// <summary>ثبت، لغو و جابه‌جایی نوبت زمان‌دار + پیامک‌ها.</summary>
public sealed class BookingService(AppDbContext db, SlotService slots, ISmsSender sms, IOptions<BookingOptions> options, IConfiguration config)
{
    private readonly BookingOptions _opt = options.Value;

    public async Task<Appointment> CreateAsync(BookingRequest r, string source = "online", bool ignoreLead = false)
    {
        var phone = Codes.NormalizePhone(r.Phone);
        if (phone == "") throw new BookingException("شماره موبایل معتبر وارد کنید", "Please enter a valid mobile number");
        var name = r.FullName.Trim();
        if (name.Length < 2) throw new BookingException("نام و نام خانوادگی را وارد کنید", "Please enter your full name");
        var service = await db.Services.FirstOrDefaultAsync(s => s.Id == r.ServiceId && s.IsActive)
            ?? throw new BookingException("خدمت انتخاب‌شده معتبر نیست", "The selected service is not available");

        // تراکنش Serializable: دو درخواست هم‌زمان نمی‌توانند یک ساعت را بگیرند
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            if (source == "online")
            {
                var now = TehranClock.Now;
                var active = await db.Appointments.CountAsync(a => a.Phone == phone && a.StartAt > now && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed));
                if (active >= _opt.MaxActivePerPhone)
                    throw new BookingException($"با این شماره حداکثر {Jalali.Digits(_opt.MaxActivePerPhone)} نوبت فعال می‌توان داشت", $"A maximum of {_opt.MaxActivePerPhone} upcoming appointments is allowed per phone number");
            }
            var candidates = new List<int>();
            foreach (var pid in await slots.EligiblePractitionersAsync(service.Id, r.PractitionerId))
                if ((await slots.FreeStartsAsync(pid, r.Date, service.DurationMinutes, ignoreLead: ignoreLead)).Contains(r.Minute)) candidates.Add(pid);
            if (candidates.Count == 0)
                throw new BookingException("متأسفانه این ساعت همین حالا رزرو شد؛ لطفاً ساعت دیگری انتخاب کنید", "Sorry, this time was just taken. Please choose another time.");
            var practitionerId = r.PractitionerId != 0 ? candidates[0] : await slots.PickLeastBusyAsync(candidates, r.Date);

            string code;
            do code = Codes.New(); while (await db.Appointments.AnyAsync(a => a.TrackingCode == code));
            var start = TehranClock.At(r.Date, r.Minute);
            var appt = new Appointment
            {
                FullName = name, Phone = phone, Email = string.IsNullOrWhiteSpace(r.Email) ? null : r.Email.Trim(),
                ServiceId = service.Id, PractitionerId = practitionerId, PreferredDate = r.Date.ToDateTime(TimeOnly.MinValue),
                StartAt = start, EndAt = start.AddMinutes(service.DurationMinutes), TrackingCode = code, Source = source,
                Lang = r.Lang == "en" ? "en" : "fa", Notes = string.IsNullOrWhiteSpace(r.Notes) ? null : r.Notes.Trim(),
                Status = _opt.AutoConfirm || source == "admin" ? AppointmentStatus.Confirmed : AppointmentStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };
            db.Appointments.Add(appt);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            await NotifyAsync(appt, appt.Status == AppointmentStatus.Confirmed ? "confirmed" : "received");
            return appt;
        });
    }

    public bool CanCustomerCancel(Appointment a) =>
        a.IsScheduled && a.Status is AppointmentStatus.Pending or AppointmentStatus.Confirmed && (a.StartAt!.Value - TehranClock.Now).TotalHours >= _opt.CancelHours;

    public async Task CancelAsync(Appointment a, string reason, bool byClinic)
    {
        if (a.Status is not (AppointmentStatus.Pending or AppointmentStatus.Confirmed))
            throw new BookingException("این نوبت قابل لغو نیست", "This appointment cannot be cancelled");
        if (!byClinic && !CanCustomerCancel(a))
            throw new BookingException($"لغو آنلاین فقط تا {Jalali.Digits(_opt.CancelHours)} ساعت قبل از نوبت ممکن است؛ لطفاً تماس بگیرید", $"Online cancellation is possible up to {_opt.CancelHours} hours before; please call the clinic");
        a.Status = AppointmentStatus.Cancelled;
        a.CancelReason = string.IsNullOrWhiteSpace(reason) ? (byClinic ? "لغو توسط کلینیک" : "لغو توسط مراجع") : reason.Trim();
        await db.SaveChangesAsync();
        if (a.IsScheduled) await NotifyAsync(a, "cancelled");
    }

    public async Task RescheduleAsync(Appointment a, int practitionerId, DateOnly date, int minute)
    {
        if (!a.IsScheduled || a.Status is not (AppointmentStatus.Pending or AppointmentStatus.Confirmed))
            throw new BookingException("فقط نوبت‌های فعال قابل جابه‌جایی‌اند", "Only active appointments can be moved");
        var duration = (int)(a.EndAt!.Value - a.StartAt!.Value).TotalMinutes;
        var free = await slots.FreeStartsAsync(practitionerId, date, duration, a.Id, ignoreLead: true);
        if (!free.Contains(minute)) throw new BookingException("این ساعت آزاد نیست", "This time is not available");
        a.PractitionerId = practitionerId;
        a.StartAt = TehranClock.At(date, minute);
        a.EndAt = a.StartAt.Value.AddMinutes(duration);
        a.PreferredDate = date.ToDateTime(TimeOnly.MinValue);
        a.ReminderSent = false;
        await db.SaveChangesAsync();
        await NotifyAsync(a, "moved");
    }

    public async Task NotifyAsync(Appointment a, string kind)
    {
        if (!a.IsScheduled) return;
        await db.Entry(a).Reference(x => x.Service).LoadAsync();
        await db.Entry(a).Reference(x => x.Practitioner).LoadAsync();
        var en = a.Lang == "en";
        var date = DateOnly.FromDateTime(a.StartAt!.Value);
        var clinic = en ? "Dr. Talia Clinic" : "کلینیک دکتر طلیاه";
        var when = $"{Jalali.Date(date, en)} {(en ? "at" : "ساعت")} {Jalali.Time(a.StartAt.Value, en)}";
        var who = en ? a.Practitioner?.NameEn : a.Practitioner?.NameFa;
        var svc = en ? a.Service?.TitleEn : a.Service?.TitleFa;
        var baseUrl = config["PublicUrl"]?.TrimEnd('/') ?? "";
        var link = $"{baseUrl}/Booking/Track?code={a.TrackingCode}";
        var text = kind switch
        {
            "confirmed" => en ? $"{a.FullName}, your appointment at {clinic} is confirmed.\n{svc} with {who}\n{when}\nCode: {a.TrackingCode}\n{link}"
                              : $"{a.FullName} عزیز، نوبت شما در {clinic} قطعی شد.\n{svc} با {who}\n{when}\nکد پیگیری: {a.TrackingCode}\n{link}",
            "received" => en ? $"{a.FullName}, your appointment request at {clinic} for {when} was received and will be confirmed shortly. Code: {a.TrackingCode}"
                             : $"{a.FullName} عزیز، نوبت {when} در {clinic} ثبت شد و به‌زودی تأیید می‌شود. کد پیگیری: {a.TrackingCode}",
            "moved" => en ? $"Your appointment at {clinic} was moved to {when} with {who}. Code: {a.TrackingCode}"
                          : $"نوبت شما در {clinic} به {when} با {who} منتقل شد. کد پیگیری: {a.TrackingCode}",
            "cancelled" => en ? $"Your appointment at {clinic} on {when} was cancelled. Code: {a.TrackingCode}"
                              : $"نوبت شما در {clinic} ({when}) لغو شد. کد پیگیری: {a.TrackingCode}",
            "reminder" => en ? $"Reminder: your appointment at {clinic} is {when} with {who}. Please arrive 10 minutes early."
                             : $"یادآوری: نوبت شما در {clinic}، {when} با {who} است. لطفاً ۱۰ دقیقه زودتر تشریف بیاورید.",
            _ => ""
        };
        if (text != "") await sms.SendAsync(a.Phone, text);
    }
}
