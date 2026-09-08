using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace TaliaBeauty.Models.ViewModels;

public sealed class AppointmentRequestViewModel : IValidatableObject
{
    [Required(ErrorMessage = "نام و نام خانوادگی الزامی است"), MaxLength(100)]
    [Display(Name = "نام و نام خانوادگی")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "شماره تماس الزامی است"), MaxLength(20)]
    [Display(Name = "شماره تماس")]
    public string Phone { get; set; } = "";

    [EmailAddress(ErrorMessage = "ایمیل معتبر نیست"), MaxLength(200)]
    [Display(Name = "ایمیل")]
    public string? Email { get; set; }

    [Display(Name = "خدمت موردنظر")]
    public int? ServiceId { get; set; }

    [Required(ErrorMessage = "تاریخ پیشنهادی الزامی است")]
    [DataType(DataType.Date)]
    [Display(Name = "تاریخ پیشنهادی")]
    public DateTime? PreferredDate { get; set; }

    [MaxLength(1000, ErrorMessage = "توضیحات نمی‌تواند بیشتر از ۱۰۰۰ کاراکتر باشد")]
    [Display(Name = "توضیحات")]
    public string? Notes { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var normalizedPhone = NormalizeDigits(Phone).Replace(" ", "").Replace("-", "");
        if (!Regex.IsMatch(normalizedPhone, @"^(?:\+98|0098|98|0)?9\d{9}$"))
            yield return new ValidationResult("شماره موبایل معتبر وارد کنید", [nameof(Phone)]);

        if (PreferredDate.HasValue && PreferredDate.Value.Date < DateTime.Today)
            yield return new ValidationResult("تاریخ پیشنهادی نمی‌تواند گذشته باشد", [nameof(PreferredDate)]);
        if (PreferredDate.HasValue && PreferredDate.Value.Date > DateTime.Today.AddYears(1))
            yield return new ValidationResult("تاریخ پیشنهادی نمی‌تواند بیشتر از یک سال آینده باشد", [nameof(PreferredDate)]);
    }

    public static string NormalizeDigits(string value)
    {
        const string persian = "۰۱۲۳۴۵۶۷۸۹";
        const string arabic = "٠١٢٣٤٥٦٧٨٩";
        for (var i = 0; i < 10; i++)
            value = value.Replace(persian[i], (char)('0' + i)).Replace(arabic[i], (char)('0' + i));
        return value;
    }
}
