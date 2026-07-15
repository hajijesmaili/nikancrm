using System.ComponentModel.DataAnnotations;

namespace NikanCRM.Models;

public class SmsTemplate
{
    public int Id { get; set; }

    [Display(Name = "کد قالب")]
    public string Code { get; set; } = string.Empty;

    [Display(Name = "عنوان")]
    public string Title { get; set; } = string.Empty;

    [Display(Name = "نوع پیامک")]
    public string MessageType { get; set; } = "عمومی";

    [Display(Name = "متن قالب")]
    public string Body { get; set; } = string.Empty;

    [Display(Name = "کد پترن ملی پیامک")]
    public string? ProviderPatternCode { get; set; }

    public bool UsePattern { get; set; } = false;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
