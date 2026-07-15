using System.ComponentModel.DataAnnotations;

namespace NikanCRM.Models;

public class AuditLogFilterViewModel
{
    [Display(Name = "جستجو")]
    public string? Q { get; set; }

    [Display(Name = "نوع فعالیت")]
    public string? ActionType { get; set; }

    [Display(Name = "موجودیت")]
    public string? EntityName { get; set; }

    [Display(Name = "کاربر")]
    public int? AppUserId { get; set; }

    [Display(Name = "از تاریخ")]
    public DateTime? FromDate { get; set; }

    [Display(Name = "تا تاریخ")]
    public DateTime? ToDate { get; set; }

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = PagingExtensions.DefaultPageSize;
}
