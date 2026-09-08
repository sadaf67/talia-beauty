using System.ComponentModel.DataAnnotations;

namespace TaliaBeauty.Models
{
    public class Testimonial
    {
        public int Id { get; set; }

        [Required, MaxLength(100)]
        public string ClientName { get; set; } = "";

        [Required]
        public string TextFa { get; set; } = "";

        public string TextEn { get; set; } = "";

        [Range(1, 5)]
        public int Rating { get; set; } = 5;

        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
