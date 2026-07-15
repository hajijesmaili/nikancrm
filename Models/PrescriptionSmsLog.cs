using System.ComponentModel.DataAnnotations;

namespace NikanCRM.Models;

public class PrescriptionSmsLog
{
    public int Id { get; set; }

    [Display(Name = "نسخه")]
    public int PrescriptionRequestId { get; set; }
    public PrescriptionRequest? PrescriptionRequest { get; set; }

    [Display(Name = "بیمار")]
    public int PatientId { get; set; }
    public Patient? Patient { get; set; }

    [Display(Name = "موبایل")]
    public string Mobile { get; set; } = string.Empty;

    [Display(Name = "متن پیامک")]
    public string Message { get; set; } = string.Empty;

    [Display(Name = "ارائه‌دهنده")]
    public string Provider { get; set; } = "ملی پیامک";

    [Display(Name = "وضعیت")]
    public string Status { get; set; } = "در صف ارسال";

    [Display(Name = "شرح خطا")]
    public string? ErrorMessage { get; set; }

    [Display(Name = "کد رهگیری")]
    public string? TrackingCode { get; set; }

    [Display(Name = "پاسخ سرویس")]
    public string? ProviderResponse { get; set; }

    [Display(Name = "کاربر ارسال‌کننده")]
    public int? SentByUserId { get; set; }
    public AppUser? SentByUser { get; set; }

    [Display(Name = "زمان ثبت")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
