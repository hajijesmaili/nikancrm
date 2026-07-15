using System.ComponentModel.DataAnnotations;

namespace NikanCRM.Models;

public class SettingOption
{
    public int Id { get; set; }

    [Required(ErrorMessage = "گروه الزامی است")]
    [Display(Name = "گروه")]
    public string GroupKey { get; set; } = string.Empty;

    [Required(ErrorMessage = "عنوان گزینه الزامی است")]
    [Display(Name = "عنوان")]
    public string Title { get; set; } = string.Empty;

    [Display(Name = "مقدار")]
    public string Value { get; set; } = string.Empty;

    [Display(Name = "ترتیب نمایش")]
    public int SortOrder { get; set; }

    [Display(Name = "فعال")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "توضیحات")]
    public string? Description { get; set; }

    [Display(Name = "مختومه‌کننده فالواپ")]
    public bool IsFollowUpClosed { get; set; }

    [Display(Name = "نیازمند تاریخ تماس مجدد")]
    public bool RequiresRetryDate { get; set; }

    [Display(Name = "بعد از این وضعیت فالواپ بعدی ساخته شود")]
    public bool CreatesNextFollowUp { get; set; }

    [Display(Name = "نمایش در عقب‌افتاده‌ها")]
    public bool ShowInOverdue { get; set; } = true;

    [Display(Name = "تاریخ ثبت")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public string DisplayValue => string.IsNullOrWhiteSpace(Value) ? Title : Value;
}
