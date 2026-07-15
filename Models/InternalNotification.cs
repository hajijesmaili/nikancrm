using System.ComponentModel.DataAnnotations;

namespace NikanCRM.Models;

public class InternalNotification
{
    public int Id { get; set; }
    [Display(Name = "عنوان")]
    public string Title { get; set; } = string.Empty;
    [Display(Name = "پیام")]
    public string Message { get; set; } = string.Empty;
    [Display(Name = "بیمار")]
    public int? PatientId { get; set; }
    public Patient? Patient { get; set; }
    [Display(Name = "کاربر هدف")]
    public int? AssignedToUserId { get; set; }
    public AppUser? AssignedToUser { get; set; }
    [Display(Name = "اولویت")]
    public string Priority { get; set; } = "عادی";
    [Display(Name = "خوانده شده؟")]
    public bool IsRead { get; set; }
    [Display(Name = "لینک")]
    public string? Url { get; set; }
    [Display(Name = "تاریخ")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
