using System.ComponentModel.DataAnnotations;

namespace TaliaBeauty.Models;

/// <summary>پزشک یا کارشناسی که نوبت به نام او ثبت می‌شود.</summary>
public class Practitioner
{
    public int Id { get; set; }

    [Required, MaxLength(120)] public string NameFa { get; set; } = "";
    [Required, MaxLength(120)] public string NameEn { get; set; } = "";
    [MaxLength(160)] public string TitleFa { get; set; } = "";
    [MaxLength(160)] public string TitleEn { get; set; } = "";
    [MaxLength(1200)] public string BioFa { get; set; } = "";
    [MaxLength(1200)] public string BioEn { get; set; } = "";
    [MaxLength(9)] public string Color { get; set; } = "#24534b";
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<PractitionerService> Services { get; set; } = [];
    public List<WorkingHour> WorkingHours { get; set; } = [];
}

public class PractitionerService
{
    public int PractitionerId { get; set; }
    public Practitioner? Practitioner { get; set; }
    public int ServiceId { get; set; }
    public Service? Service { get; set; }
}

/// <summary>شیفت هفتگی. Weekday: ۰ = شنبه … ۶ = جمعه؛ ساعت‌ها به دقیقه از نیمه‌شب.</summary>
public class WorkingHour
{
    public int PractitionerId { get; set; }
    public Practitioner? Practitioner { get; set; }
    public int Weekday { get; set; }
    public int StartMinute { get; set; }
    public int EndMinute { get; set; }
    public int? BreakStartMinute { get; set; }
    public int? BreakEndMinute { get; set; }
}

/// <summary>مرخصی یک نفر یا تعطیلی کل کلینیک (PractitionerId خالی). ساعت خالی = تمام روز.</summary>
public class TimeOff
{
    public int Id { get; set; }
    public int? PractitionerId { get; set; }
    public Practitioner? Practitioner { get; set; }
    public DateOnly DateFrom { get; set; }
    public DateOnly DateTo { get; set; }
    public int? StartMinute { get; set; }
    public int? EndMinute { get; set; }
    [MaxLength(200)] public string Reason { get; set; } = "";
}
