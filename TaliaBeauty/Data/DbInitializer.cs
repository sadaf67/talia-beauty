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
