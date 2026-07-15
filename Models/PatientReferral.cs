using System.ComponentModel.DataAnnotations;

namespace NikanCRM.Models;

public class PatientReferral
{
    public int Id { get; set; }

    [Required(ErrorMessage = "انتخاب بیمار الزامی است")]
    [Display(Name = "بیمار")]
    public int PatientId { get; set; }
    public Patient? Patient { get; set; }

    [Required(ErrorMessage = "نوع ارجاع الزامی است")]
    [Display(Name = "نوع ارجاع")]
    public string ReferralType { get; set; } = string.Empty;

    [Display(Name = "عنوان / شرح ارجاع")]
    public string? Title { get; set; }

    [Display(Name = "واحد مقصد")]
    public string? DestinationUnit { get; set; }

    [Display(Name = "مسئول انجام")]
    public int? AssignedToUserId { get; set; }
    public AppUser? AssignedToUser { get; set; }

    [Display(Name = "ثبت‌کننده")]
    public int? CreatedByUserId { get; set; }
    public AppUser? CreatedByUser { get; set; }

    [Display(Name = "اولویت")]
    public string Priority { get; set; } = "عادی";

    [Display(Name = "وضعیت")]
    public string Status { get; set; } = "ثبت شده";

    [Display(Name = "تاریخ ارجاع")]
    public DateTime ReferralDate { get; set; } = DateTime.Now;

    [Display(Name = "تاریخ مورد انتظار انجام")]
    public DateTime? DueDate { get; set; }

    [Display(Name = "تاریخ انجام")]
    public DateTime? CompletedAt { get; set; }

    [Display(Name = "توضیحات")]
    public string? Description { get; set; }

    [Display(Name = "نتیجه ارجاع")]
    public string? Result { get; set; }


    [Display(Name = "ارجاع تکرارشونده")]
    public bool IsRecurring { get; set; }

    [Display(Name = "الگوی تکرار")]
    public string? RecurrencePattern { get; set; }

    [Display(Name = "تاریخ شروع تکرار")]
    public DateTime? RecurrenceStartDate { get; set; }

    [Display(Name = "تاریخ پایان تکرار")]
    public DateTime? RecurrenceEndDate { get; set; }

    [Display(Name = "تعداد جلسات")]
    public int? RecurrenceCount { get; set; }

    [Display(Name = "شناسه گروه تکرار")]
    public string? RecurringGroupId { get; set; }

    [Display(Name = "تاریخ ثبت")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<FollowUp> FollowUps { get; set; } = new List<FollowUp>();

    public string DisplayTitle => string.IsNullOrWhiteSpace(Title) ? ReferralType : $"{ReferralType} - {Title}";
}
