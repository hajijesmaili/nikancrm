using System.ComponentModel.DataAnnotations;

namespace NikanCRM.Models;

public class ActivityLog
{
    public int Id { get; set; }
    [Display(Name = "بیمار")]
    public int? PatientId { get; set; }
    public Patient? Patient { get; set; }
    [Display(Name = "کاربر")]
    public int? AppUserId { get; set; }
    public AppUser? AppUser { get; set; }
    [Display(Name = "نوع فعالیت")]
    [StringLength(100)]
    public string ActionType { get; set; } = string.Empty;
    [Display(Name = "شرح فعالیت")]
    public string Description { get; set; } = string.Empty;
    [Display(Name = "موجودیت")]
    [StringLength(100)]
    public string? EntityName { get; set; }
    [Display(Name = "شناسه موجودیت")]
    public int? EntityId { get; set; }
    [Display(Name = "IP")]
    [StringLength(100)]
    public string? IpAddress { get; set; }
    [Display(Name = "مرورگر / دستگاه")]
    [StringLength(512)]
    public string? UserAgent { get; set; }
    [Display(Name = "مسیر درخواست")]
    [StringLength(512)]
    public string? RequestPath { get; set; }
    [Display(Name = "متد")]
    [StringLength(20)]
    public string? HttpMethod { get; set; }
    [Display(Name = "تاریخ")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
