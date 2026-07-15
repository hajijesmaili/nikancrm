using System.ComponentModel.DataAnnotations;

namespace NikanCRM.Models;

public class PatientLabTest
{
    public int Id { get; set; }

    [Display(Name = "بیمار")]
    public int PatientId { get; set; }
    public Patient? Patient { get; set; }

    [Required(ErrorMessage = "نام آزمایش الزامی است")]
    [Display(Name = "نام آزمایش")]
    public string TestName { get; set; } = string.Empty;

    [Display(Name = "تاریخ آزمایش")]
    public DateTime TestDate { get; set; } = DateTime.Now;

    [Required(ErrorMessage = "مقدار آزمایش الزامی است")]
    [Display(Name = "مقدار")]
    public decimal Value { get; set; }

    [Display(Name = "واحد")]
    public string? Unit { get; set; }

    [Display(Name = "محدوده نرمال")]
    public string? ReferenceRange { get; set; }

    [Display(Name = "توضیحات")]
    public string? Note { get; set; }

    [Display(Name = "تاریخ ثبت")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
