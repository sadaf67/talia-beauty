using Microsoft.EntityFrameworkCore;
using TaliaBeauty.Models;

namespace TaliaBeauty.Data;

public static class DbInitializer
{
    public static async Task SeedContentAsync(AppDbContext db, bool demoContentEnabled)
    {
        if (!demoContentEnabled) return;

        await SeedServicesAsync(db);
        await SeedTestimonialsAsync(db);
        await SeedGalleryAsync(db);
        await db.SaveChangesAsync();
        await SeedPractitionersAsync(db);
    }

    // کادر درمان نمونه + شیفت‌ها مطابق ساعات کاری نمایشی (شنبه تا چهارشنبه ۱۰–۱۹، پنجشنبه ۱۰–۱۵)
    private static async Task SeedPractitionersAsync(AppDbContext db)
    {
        if (await db.Practitioners.AnyAsync()) return;

        var durations = new Dictionary<string, int>
        {
            ["Artful Botox"] = 45, ["Signature Lip Design"] = 60, ["Glass Skin Protocol"] = 75,
            ["Skin Laser Atelier"] = 45, ["Collagen Reset"] = 60, ["Event Glow"] = 60
        };
        var services = await db.Services.ToListAsync();
        foreach (var s in services)
            if (durations.TryGetValue(s.TitleEn, out var d)) s.DurationMinutes = d;

        int[] Ids(params string[] titles) => services.Where(s => titles.Length == 0 || titles.Contains(s.TitleEn)).Select(s => s.Id).ToArray();
        var team = new (Practitioner P, int[] Services, int[] Days)[]
        {
            (new Practitioner { NameFa = "دکتر طلیاه", NameEn = "Dr. Talia", TitleFa = "پزشک زیبایی · مدیر کلینیک", TitleEn = "Aesthetic Physician · Medical Director",
                BioFa = "تمرکز بر نتیجهٔ طبیعی و برنامهٔ درمان شخصی‌سازی‌شده (پروفایل نمایشی).", BioEn = "Focused on natural results and individualized treatment plans (demo profile).", Color = "#173b36", SortOrder = 1 },
                Ids(), [0, 1, 2, 3, 5]),
            (new Practitioner { NameFa = "دکتر نیلوفر کاظمی", NameEn = "Dr. Niloufar Kazemi", TitleFa = "پزشک لیزر و جوان‌سازی", TitleEn = "Laser & Rejuvenation Physician",
                BioFa = "لیزر، بازسازی کلاژن و درمان‌های بدون دورهٔ نقاهت (پروفایل نمایشی).", BioEn = "Laser, collagen remodeling and low-downtime treatments (demo profile).", Color = "#b59a68", SortOrder = 2 },
                Ids("Skin Laser Atelier", "Collagen Reset", "Event Glow", "Artful Botox"), [0, 2, 3, 4, 5]),
            (new Practitioner { NameFa = "مهتاب سلیمی", NameEn = "Mahtab Salimi", TitleFa = "کارشناس مراقبت پوست", TitleEn = "Skin Care Specialist",
                BioFa = "پروتکل‌های آبرسانی و مراقبت پوست پیش از رویداد (پروفایل نمایشی).", BioEn = "Hydration protocols and pre-event skin preparation (demo profile).", Color = "#7a8f6b", SortOrder = 3 },
                Ids("Glass Skin Protocol", "Event Glow"), [0, 1, 2, 3, 4, 5])
        };
        foreach (var (p, svcIds, days) in team)
        {
            p.Services = svcIds.Select(id => new PractitionerService { ServiceId = id }).ToList();
            p.WorkingHours = days.Select(d => d == 5
                ? new WorkingHour { Weekday = d, StartMinute = 600, EndMinute = 900 }
                : new WorkingHour { Weekday = d, StartMinute = 600, EndMinute = 1140, BreakStartMinute = 840, BreakEndMinute = 870 }).ToList();
            db.Practitioners.Add(p);
        }
        await db.SaveChangesAsync();
    }

    private static async Task SeedServicesAsync(AppDbContext db)
    {
        if (await db.Services.AnyAsync(s => s.TitleEn == "Artful Botox")) return;

        var existing = await db.Services.OrderBy(s => s.Id).Take(4).ToListAsync();
        var demoServices = new[]
        {
            new Service
            {
                TitleFa = "بوتاکس ظریف", TitleEn = "Artful Botox",
                DescriptionFa = "اصلاح سنجیده خطوط پویا با هدف حفظ حالت طبیعی ابرو، نگاه و لبخند.",
                DescriptionEn = "A measured approach to dynamic lines, designed to preserve natural expression.",
                IconClass = "fa-wand-magic-sparkles", Price = 4_900_000, SortOrder = 1, IsActive = true
            },
            new Service
            {
                TitleFa = "فرم‌دهی امضای لب", TitleEn = "Signature Lip Design",
                DescriptionFa = "طراحی فرم لب بر اساس تناسب نیم‌رخ و چهره؛ بدون حجم‌دهی اغراق‌شده.",
                DescriptionEn = "Lip design based on facial balance and profile, without exaggerated volume.",
                IconClass = "fa-feather", Price = 6_800_000, SortOrder = 2, IsActive = true
            },
            new Service
            {
                TitleFa = "پروتکل پوست شیشه‌ای", TitleEn = "Glass Skin Protocol",
                DescriptionFa = "برنامه چندمرحله‌ای آبرسانی، لایه‌برداری ملایم و مراقبت خانگی برای شفافیت پوست.",
                DescriptionEn = "A multi-step hydration, gentle resurfacing and home-care plan for luminous skin.",
                IconClass = "fa-droplet", Price = 3_600_000, SortOrder = 3, IsActive = true
            },
            new Service
            {
                TitleFa = "لیزر آتلیه پوست", TitleEn = "Skin Laser Atelier",
                DescriptionFa = "انتخاب پارامترهای اختصاصی بر اساس تیپ پوست، ناحیه درمان و حساسیت فردی.",
                DescriptionEn = "Personalized laser parameters based on skin type, treatment area and sensitivity.",
                IconClass = "fa-sun", Price = 2_400_000, SortOrder = 4, IsActive = true
            }
        };

        for (var i = 0; i < existing.Count; i++)
        {
            var target = existing[i];
            var source = demoServices[i];
            target.TitleFa = source.TitleFa;
            target.TitleEn = source.TitleEn;
            target.DescriptionFa = source.DescriptionFa;
            target.DescriptionEn = source.DescriptionEn;
            target.IconClass = source.IconClass;
            target.Price = source.Price;
            target.SortOrder = source.SortOrder;
            target.IsActive = true;
        }

        db.Services.AddRange(
            new Service
            {
                TitleFa = "بازآفرینی کلاژن", TitleEn = "Collagen Reset",
                DescriptionFa = "مسیر ترکیبی و تدریجی برای بهبود بافت و قوام پوست، متناسب با زمان بازیابی شما.",
                DescriptionEn = "A gradual combined plan for texture and firmness, tailored to your recovery time.",
                IconClass = "fa-layer-group", Price = 5_200_000, SortOrder = 5, IsActive = true
            },
            new Service
            {
                TitleFa = "درخشش پیش از رویداد", TitleEn = "Event Glow",
                DescriptionFa = "برنامه کم‌ریسک و بدون دوره نقاهت برای آماده‌سازی پوست پیش از یک روز مهم.",
                DescriptionEn = "A low-downtime skin preparation plan before an important occasion.",
                IconClass = "fa-champagne-glasses", Price = 3_200_000, SortOrder = 6, IsActive = true
            });
    }

    private static async Task SeedTestimonialsAsync(AppDbContext db)
    {
        const string marker = "چهره‌ام هنوز خودم بود؛ فقط آرام‌تر و شاداب‌تر.";
        if (await db.Testimonials.AnyAsync(t => t.TextFa == marker)) return;

        var originalSamples = await db.Testimonials
            .Where(t => t.TextFa == "از توضیح شفاف روند درمان و پیگیری بعد از مراجعه بسیار راضی بودم."
                     || t.TextFa == "نتیجه طبیعی بود و قبل از هر تصمیمی همه گزینه‌ها با حوصله بررسی شد.")
            .ToListAsync();
        db.Testimonials.RemoveRange(originalSamples);

        db.Testimonials.AddRange(
            new Testimonial
            {
                ClientName = "نازنین",
                TextFa = marker,
                TextEn = "I still looked like myself—just more rested and refreshed.",
                Rating = 5, IsActive = true
            },
            new Testimonial
            {
                ClientName = "ساغر",
                TextFa = "بیشتر از نتیجه، شفافیت مشاوره برایم ارزشمند بود؛ حتی یک درمان غیرضروری را پیشنهاد نکردند.",
                TextEn = "The clarity of the consultation mattered as much as the result; nothing unnecessary was suggested.",
                Rating = 5, IsActive = true
            },
            new Testimonial
            {
                ClientName = "یلدا",
                TextFa = "برنامه «درخشش پیش از رویداد» دقیق، آرام و بدون غافلگیری بود؛ همان چیزی که برای مراسمم می‌خواستم.",
                TextEn = "The Event Glow plan was calm, precise and predictable—exactly what I wanted before my event.",
                Rating = 5, IsActive = true
            });
    }

    private static async Task SeedGalleryAsync(AppDbContext db)
    {
        const string markerPath = "/images/clinic-reception-demo.png";
        if (await db.GalleryItems.AnyAsync(g => g.ImagePath == markerPath)) return;

        db.GalleryItems.AddRange(
            new GalleryItem
            {
                ImagePath = markerPath,
                CaptionFa = "سکوت، نور و حریم شخصی در فضای پذیرش",
                CaptionEn = "Quiet light and privacy in the reception space",
                Category = "فضای کلینیک · نمایشی", SortOrder = 1, IsActive = true
            },
            new GalleryItem
            {
                ImagePath = "/images/skin-consultation-demo.png",
                CaptionFa = "جزئیات یک مشاوره شخصی‌سازی‌شده",
                CaptionEn = "Details of a personalized skin consultation",
                Category = "مشاوره · نمایشی", SortOrder = 2, IsActive = true
            },
            new GalleryItem
            {
                ImagePath = "/images/dr-talia-hero.png",
                CaptionFa = "زیبایی طبیعی، با نگاه سنجیده",
                CaptionEn = "Natural beauty, approached with restraint",
                Category = "هویت برند · نمایشی", SortOrder = 3, IsActive = true
            });
    }
}
