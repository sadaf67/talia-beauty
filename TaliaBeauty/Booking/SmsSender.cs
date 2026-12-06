using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TaliaBeauty.Data;
using TaliaBeauty.Models;

namespace TaliaBeauty.Booking;

public interface ISmsSender
{
    Task<bool> SendAsync(string phone, string text);
}

/// <summary>کاوه‌نگار یا sms.ir؛ در حالت none فقط در لاگ نوشته می‌شود. خطای پیامک هرگز ثبت نوبت را خراب نمی‌کند.</summary>
public sealed class SmsSender(HttpClient http, IOptions<SmsOptions> options, ILogger<SmsSender> log) : ISmsSender
{
    private readonly SmsOptions _o = options.Value;

    public async Task<bool> SendAsync(string phone, string text)
    {
        try
        {
            switch (_o.Provider.ToLowerInvariant())
            {
                case "kavenegar":
                {
                    var url = $"https://api.kavenegar.com/v1/{Uri.EscapeDataString(_o.ApiKey)}/sms/send.json?receptor={phone}&message={Uri.EscapeDataString(text)}" +
                              (string.IsNullOrEmpty(_o.Sender) ? "" : $"&sender={Uri.EscapeDataString(_o.Sender)}");
                    var res = await http.GetAsync(url);
                    res.EnsureSuccessStatusCode();
                    break;
                }
                case "smsir":
                {
                    using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.sms.ir/v1/send/bulk")
                    {
                        Content = JsonContent.Create(new { lineNumber = long.Parse(_o.Sender), messageText = text, mobiles = new[] { phone } })
                    };
                    req.Headers.Add("x-api-key", _o.ApiKey);
                    var res = await http.SendAsync(req);
                    res.EnsureSuccessStatusCode();
                    break;
                }
                default:
                    log.LogInformation("[SMS → {Phone}] {Text}", phone, text.Replace('\n', ' '));
                    break;
            }
            return true;
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "ارسال پیامک به {Phone} ناموفق بود", phone);
            return false;
        }
    }
}

/// <summary>هر ۵ دقیقه نوبت‌های نزدیک را پیدا و پیامک یادآوری می‌فرستد.</summary>
public sealed class ReminderWorker(IServiceScopeFactory scopes, IOptions<BookingOptions> options, ILogger<ReminderWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var booking = scope.ServiceProvider.GetRequiredService<BookingService>();
                var now = TehranClock.Now;
                var until = now.AddHours(options.Value.ReminderHours);
                var due = await db.Appointments.Where(a => !a.ReminderSent && a.Status == AppointmentStatus.Confirmed && a.StartAt > now && a.StartAt <= until)
                    .OrderBy(a => a.StartAt).Take(100).ToListAsync(stoppingToken);
                foreach (var a in due)
                {
                    // نوبتی که همین الان ثبت شده پیامک تأیید را تازه گرفته
                    if ((DateTime.UtcNow - a.CreatedAt).TotalHours >= 1) await booking.NotifyAsync(a, "reminder");
                    a.ReminderSent = true;
                }
                if (due.Count > 0) await db.SaveChangesAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogWarning(ex, "خطا در ارسال یادآوری نوبت");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
