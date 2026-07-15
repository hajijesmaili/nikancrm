using System.ComponentModel.DataAnnotations;

namespace NikanCRM.Models;

public class SmsMessageLog
{
    public int Id { get; set; }

    [Display(Name = "شماره گیرنده")]
    public string RecipientMobile { get; set; } = string.Empty;

    [Display(Name = "متن پیامک")]
    public string MessageText { get; set; } = string.Empty;

    [Display(Name = "نوع پیامک")]
    public string MessageType { get; set; } = "عمومی";

    [Display(Name = "ارائه‌دهنده")]
    public string Provider { get; set; } = "ملی پیامک";

    [Display(Name = "وضعیت")]
    public string Status { get; set; } = "در انتظار ارسال";

    [Display(Name = "کد پاسخ ارائه‌دهنده")]
    public string? ProviderStatusCode { get; set; }

    [Display(Name = "شناسه پیامک")]
    public string? ProviderMessageId { get; set; }

    [Display(Name = "پاسخ ارائه‌دهنده")]
    public string? ProviderResponse { get; set; }

    [Display(Name = "خطا")]
    public string? ErrorMessage { get; set; }

    [Display(Name = "نام موجودیت")]
    public string? EntityName { get; set; }

    [Display(Name = "شناسه موجودیت")]
    public int? EntityId { get; set; }

    [Display(Name = "بیمار")]
    public int? PatientId { get; set; }
    public Patient? Patient { get; set; }

    [Display(Name = "کاربر ارسال‌کننده")]
    public int? CreatedByUserId { get; set; }
    public AppUser? CreatedByUser { get; set; }

    [Display(Name = "تاریخ ایجاد")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [Display(Name = "تاریخ ارسال")]
    public DateTime? SentAt { get; set; }
}
