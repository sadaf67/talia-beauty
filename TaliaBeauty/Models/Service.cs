using System.ComponentModel.DataAnnotations;

namespace TaliaBeauty.Models
{
    public class Service
    {
        public int Id { get; set; }

        [Required, MaxLength(200)]
        public string TitleFa { get; set; } = "";

        [Required, MaxLength(200)]
        public string TitleEn { get; set; } = "";

        [MaxLength(1200)]
        public string DescriptionFa { get; set; } = "";
        [MaxLength(1200)]
        public string DescriptionEn { get; set; } = "";

        [MaxLength(60)]
        public string? IconClass { get; set; }
        [System.ComponentModel.DataAnnotations.Schema.Column(TypeName = "decimal(18,2)")]
        public decimal? Price { get; set; }
        public int SortOrder { get; set; }
        /// <summary>مدت جلسه برای محاسبهٔ ساعت‌های خالی (دقیقه).</summary>
        public int DurationMinutes { get; set; } = 60;
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
