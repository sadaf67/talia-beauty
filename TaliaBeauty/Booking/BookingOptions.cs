using System.Globalization;
using System.Security.Cryptography;

namespace TaliaBeauty.Booking;

public sealed class BookingOptions
{
    /// <summary>اگر false باشد نوبت آنلاین «در انتظار تأیید» ثبت می‌شود (ساعت برای بیمار رزرو می‌ماند).</summary>
    public bool AutoConfirm { get; set; } = true;
    public int SlotStepMinutes { get; set; } = 15;
    /// <summary>حداقل فاصله از اکنون تا اولین نوبت قابل رزرو.</summary>
    public int LeadMinutes { get; set; } = 120;
    public int MaxDaysAhead { get; set; } = 30;
    /// <summary>لغو آنلاین فقط تا این تعداد ساعت قبل از نوبت.</summary>
    public int CancelHours { get; set; } = 24;
    public int ReminderHours { get; set; } = 24;
    public int MaxActivePerPhone { get; set; } = 3;
}

public sealed class SmsOptions
{
    /// <summary>none | kavenegar | smsir</summary>
    public string Provider { get; set; } = "none";
    public string ApiKey { get; set; } = "";
    public string Sender { get; set; } = "";
}

/// <summary>ساعت تهران (ایران از ۱۴۰۱ ساعت تابستانی ندارد: UTC+03:30).</summary>
public static class TehranClock
{
    public static DateTime Now => DateTime.UtcNow.AddMinutes(210);
    public static DateOnly Today => DateOnly.FromDateTime(Now);
    public static int MinuteOfDay(DateTime t) => t.Hour * 60 + t.Minute;
    /// <summary>۰ = شنبه … ۶ = جمعه</summary>
    public static int PersianWeekday(DateOnly d) => ((int)d.DayOfWeek + 1) % 7;
    public static DateTime At(DateOnly d, int minute) => d.ToDateTime(TimeOnly.MinValue).AddMinutes(minute);
}

public static class Jalali
{
    private static readonly PersianCalendar Pc = new();
    private static readonly string[] MonthsFa = ["فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور", "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند"];
    public static readonly string[] WeekdaysFa = ["شنبه", "یکشنبه", "دوشنبه", "سه‌شنبه", "چهارشنبه", "پنجشنبه", "جمعه"];
    public static readonly string[] WeekdaysEn = ["Saturday", "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday"];

    public static string Digits(string s) => string.Concat(s.Select(c => c is >= '0' and <= '9' ? (char)('۰' + (c - '0')) : c));
    public static string Digits(int n) => Digits(n.ToString(CultureInfo.InvariantCulture));

    public static (int Year, int Month, int Day) Parts(DateOnly d)
    {
        var dt = d.ToDateTime(TimeOnly.MinValue);
        return (Pc.GetYear(dt), Pc.GetMonth(dt), Pc.GetDayOfMonth(dt));
    }
    public static string MonthName(DateOnly d) => MonthsFa[Parts(d).Month - 1];
    public static string Weekday(DateOnly d, bool en) => (en ? WeekdaysEn : WeekdaysFa)[TehranClock.PersianWeekday(d)];

    /// <summary>«چهارشنبه ۱۲ آذر» یا «Wednesday, Dec 3»</summary>
    public static string Date(DateOnly d, bool en = false, bool year = false)
    {
        if (en) return d.ToString(year ? "dddd, MMM d, yyyy" : "dddd, MMM d", CultureInfo.InvariantCulture);
        var p = Parts(d);
        return $"{Weekday(d, false)} {Digits(p.Day)} {MonthsFa[p.Month - 1]}{(year ? " " + Digits(p.Year) : "")}";
    }
    public static string Short(DateOnly d, bool en = false) => en ? d.ToString("MMM d", CultureInfo.InvariantCulture) : $"{Digits(Parts(d).Day)} {MonthName(d)}";
    public static string Time(int minute, bool en = false)
    {
        var s = $"{minute / 60:00}:{minute % 60:00}";
        return en ? s : Digits(s);
    }
    public static string Time(DateTime t, bool en = false) => Time(TehranClock.MinuteOfDay(t), en);
}

public static class Codes
{
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    public static string New(int len = 8) => string.Concat(Enumerable.Range(0, len).Select(_ => Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)]));

    /// <summary>تبدیل به قالب 09xxxxxxxxx یا رشتهٔ خالی.</summary>
    public static string NormalizePhone(string? v)
    {
        var s = new string(Models.ViewModels.AppointmentRequestViewModel.NormalizeDigits(v ?? "").Where(char.IsAsciiDigit).ToArray());
        if (s.StartsWith("0098")) s = "0" + s[4..];
        else if (s.StartsWith("98") && s.Length == 12) s = "0" + s[2..];
        else if (s.Length == 10 && s.StartsWith('9')) s = "0" + s;
        return s.Length == 11 && s.StartsWith("09") ? s : "";
    }
}
