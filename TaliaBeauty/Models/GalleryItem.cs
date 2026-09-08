using System.ComponentModel.DataAnnotations;

namespace TaliaBeauty.Models
{
    public class GalleryItem
    {
        public int Id { get; set; }

        [Required, MaxLength(300)]
        public string ImagePath { get; set; } = "";

        [MaxLength(300)]
        public string CaptionFa { get; set; } = "";
        [MaxLength(300)]
        public string CaptionEn { get; set; } = "";

        [MaxLength(100)]
        public string? Category { get; set; }
        public bool IsBeforeAfter { get; set; }
        public string? BeforeImagePath { get; set; }

        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
