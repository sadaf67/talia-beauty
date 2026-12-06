using System.ComponentModel.DataAnnotations;

namespace TaliaBeauty.Models.ViewModels;

public sealed class ServiceFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "عنوان فارسی الزامی است"), MaxLength(200)]
    public string TitleFa { get; set; } = "";

    [Required(ErrorMessage = "عنوان انگلیسی الزامی است"), MaxLength(200)]
    public string TitleEn { get; set; } = "";

    [MaxLength(1200)]
    public string DescriptionFa { get; set; } = "";

    [MaxLength(1200)]
    public string DescriptionEn { get; set; } = "";

    [MaxLength(60)]
    public string? IconClass { get; set; }

    [Range(0, 1_000_000_000, ErrorMessage = "قیمت معتبر نیست")]
    public decimal? Price { get; set; }

    [Range(0, 10_000)]
    public int SortOrder { get; set; } = 1;

    public bool IsActive { get; set; } = true;

    [Range(5, 720, ErrorMessage = "مدت جلسه بین ۵ تا ۷۲۰ دقیقه است")]
    public int DurationMinutes { get; set; } = 60;
}
