using System.ComponentModel.DataAnnotations;

namespace NikanCRM.Models;

public class PrescriptionRequestAttachment
{
    public int Id { get; set; }

    [Display(Name = "درخواست نسخه")]
    public int PrescriptionRequestId { get; set; }
    public PrescriptionRequest? PrescriptionRequest { get; set; }

    [Display(Name = "بیمار")]
    public int PatientId { get; set; }
    public Patient? Patient { get; set; }

    [Display(Name = "نام فایل")]
    public string OriginalFileName { get; set; } = string.Empty;

    [Display(Name = "مسیر فایل")]
    public string FilePath { get; set; } = string.Empty;

    [Display(Name = "نوع فایل")]
    public string? ContentType { get; set; }

    [Display(Name = "حجم فایل")]
    public long FileSize { get; set; }

    [Display(Name = "نوع پیوست")]
    public string AttachmentType { get; set; } = "مدرک نسخه";

    [Display(Name = "تاریخ ثبت")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
