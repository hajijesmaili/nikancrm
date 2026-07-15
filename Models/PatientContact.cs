using System.ComponentModel.DataAnnotations;

namespace NikanCRM.Models;

public class PatientContact
{
    public int Id { get; set; }

    [Display(Name = "بیمار")]
    public int PatientId { get; set; }
    public Patient? Patient { get; set; }

    [Required(ErrorMessage = "نام مخاطب الزامی است")]
    [Display(Name = "نام مخاطب")]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "نسبت با بیمار")]
    public string? Relationship { get; set; }

    [Required(ErrorMessage = "شماره موبایل الزامی است")]
    [Display(Name = "موبایل")]
    public string Mobile { get; set; } = string.Empty;

    [Display(Name = "تلفن ثابت")]
    public string? Phone { get; set; }

    [Display(Name = "اولویت تماس")]
    public int Priority { get; set; } = 1;

    [Display(Name = "مخاطب اصلی")]
    public bool IsPrimary { get; set; } = false;

    [Display(Name = "فعال")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "توضیحات")]
    public string? Description { get; set; }

    [Display(Name = "تاریخ ایجاد")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
