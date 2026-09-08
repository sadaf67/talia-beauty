using System.ComponentModel.DataAnnotations;

namespace TaliaBeauty.Models
{
    public enum AppointmentStatus
    {
        Pending,
        Confirmed,
        Cancelled,
        Completed
    }

    public class Appointment
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "نام و نام خانوادگی الزامی است"), MaxLength(100)]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "شماره تماس الزامی است"), MaxLength(20)]
        public string Phone { get; set; } = "";

        [EmailAddress(ErrorMessage = "ایمیل معتبر نیست"), MaxLength(200)]
        public string? Email { get; set; }

        public int? ServiceId { get; set; }
        public Service? Service { get; set; }

        [Required(ErrorMessage = "تاریخ پیشنهادی الزامی است")]
        public DateTime PreferredDate { get; set; }

        [MaxLength(1000)]
        public string? Notes { get; set; }

        public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
