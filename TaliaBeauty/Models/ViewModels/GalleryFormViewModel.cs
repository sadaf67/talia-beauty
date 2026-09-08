using System.ComponentModel.DataAnnotations;

namespace TaliaBeauty.Models.ViewModels;

public sealed class GalleryFormViewModel
{
    [MaxLength(300)]
    public string CaptionFa { get; set; } = "";

    [MaxLength(300)]
    public string CaptionEn { get; set; } = "";

    [MaxLength(100)]
    public string? Category { get; set; }

    [Range(0, 10_000)]
    public int SortOrder { get; set; } = 1;
}
