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
        public DbSet<Practitioner> Practitioners { get; set; }
        public DbSet<PractitionerService> PractitionerServices { get; set; }
        public DbSet<WorkingHour> WorkingHours { get; set; }
        public DbSet<TimeOff> TimeOffs { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<PractitionerService>().HasKey(x => new { x.PractitionerId, x.ServiceId });
            builder.Entity<PractitionerService>().HasOne(x => x.Practitioner).WithMany(p => p.Services).HasForeignKey(x => x.PractitionerId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<PractitionerService>().HasOne(x => x.Service).WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<WorkingHour>().HasKey(x => new { x.PractitionerId, x.Weekday });
            builder.Entity<WorkingHour>().HasOne(x => x.Practitioner).WithMany(p => p.WorkingHours).HasForeignKey(x => x.PractitionerId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<TimeOff>().HasOne(x => x.Practitioner).WithMany().HasForeignKey(x => x.PractitionerId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<TimeOff>().HasIndex(x => new { x.DateFrom, x.DateTo });
            builder.Entity<Appointment>().HasOne(a => a.Practitioner).WithMany().HasForeignKey(a => a.PractitionerId).OnDelete(DeleteBehavior.SetNull);
            builder.Entity<Appointment>().HasIndex(a => a.TrackingCode).IsUnique().HasFilter("[TrackingCode] IS NOT NULL");
            builder.Entity<Appointment>().HasIndex(a => new { a.PractitionerId, a.StartAt });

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
