using System.ComponentModel.DataAnnotations;

namespace NikanCRM.Models;

public class PatientFile
{
    public int Id { get; set; }
    [Display(Name = "بیمار")]
    public int PatientId { get; set; }
    public Patient? Patient { get; set; }
    [Required(ErrorMessage = "عنوان فایل الزامی است")]
    [Display(Name = "عنوان")]
    public string Title { get; set; } = string.Empty;
    [Display(Name = "نوع مدرک")]
    public string FileCategory { get; set; } = "سایر";
    [Display(Name = "نام فایل")]
    public string? FileName { get; set; }
    [Display(Name = "مسیر فایل")]
    public string? FilePath { get; set; }
    [Display(Name = "نوع فایل")]
    public string? ContentType { get; set; }
    [Display(Name = "توضیحات")]
    public string? Description { get; set; }
    [Display(Name = "ثبت‌کننده")]
    public int? CreatedByUserId { get; set; }
    public AppUser? CreatedByUser { get; set; }
    [Display(Name = "تاریخ ثبت")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
