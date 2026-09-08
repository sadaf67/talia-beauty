using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TaliaBeauty.Models;

namespace TaliaBeauty.Data
{
    public class AppDbContext : IdentityDbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Service> Services { get; set; }
        public DbSet<GalleryItem> GalleryItems { get; set; }
        public DbSet<Appointment> Appointments { get; set; }
        public DbSet<Testimonial> Testimonials { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            var seededAt = new DateTime(2026, 6, 15, 12, 0, 0, DateTimeKind.Utc);

            builder.Entity<Service>().HasData(
                new Service { Id = 1, TitleFa = "تزریق بوتاکس", TitleEn = "Botox Injection", DescriptionFa = "جوانسازی پوست با تزریق بوتاکس تخصصی", DescriptionEn = "Skin rejuvenation with professional botox injection", IconClass = "fa-syringe", Price = 2500000, SortOrder = 1, CreatedAt = seededAt },
                new Service { Id = 2, TitleFa = "فیلر لب", TitleEn = "Lip Filler", DescriptionFa = "حجم‌دهی و زیباسازی لب با فیلر", DescriptionEn = "Lip volumizing and beautification with filler", IconClass = "fa-kiss-wink-heart", Price = 3000000, SortOrder = 2, CreatedAt = seededAt },
                new Service { Id = 3, TitleFa = "لیزر موهای زائد", TitleEn = "Laser Hair Removal", DescriptionFa = "حذف دائمی موهای زائد با لیزر پیشرفته", DescriptionEn = "Permanent hair removal with advanced laser", IconClass = "fa-star", Price = 1500000, SortOrder = 3, CreatedAt = seededAt },
                new Service { Id = 4, TitleFa = "مزوتراپی", TitleEn = "Mesotherapy", DescriptionFa = "تغذیه و آبرسانی عمیق پوست", DescriptionEn = "Deep skin nourishment and hydration", IconClass = "fa-spa", Price = 2000000, SortOrder = 4, CreatedAt = seededAt }
            );
        }
    }
}
