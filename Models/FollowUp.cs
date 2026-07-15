using System.ComponentModel.DataAnnotations;

namespace NikanCRM.Models;

public class FollowUp
{
    public int Id { get; set; }

    [Required(ErrorMessage = "انتخاب بیمار الزامی است")]
    [Display(Name = "بیمار")]
    public int PatientId { get; set; }
    public Patient? Patient { get; set; }

    [Required(ErrorMessage = "تاریخ فالواپ الزامی است")]
    [Display(Name = "تاریخ فالواپ")]
    public DateTime FollowUpDate { get; set; } = DateTime.Now;

    [Required(ErrorMessage = "موضوع فالواپ الزامی است")]
    [Display(Name = "موضوع")]
    public string Subject { get; set; } = string.Empty;

    [Display(Name = "ثبت‌کننده")]
    public int? CreatedByUserId { get; set; }
    public AppUser? CreatedByUser { get; set; }

    [Display(Name = "مسئول فالواپ")]
    public int? AssignedToUserId { get; set; }
    public AppUser? AssignedToUser { get; set; }

    [Display(Name = "مربوط به ارجاع / مسیر درمان")]
    public int? PatientReferralId { get; set; }
    public PatientReferral? PatientReferral { get; set; }

    [Display(Name = "نتیجه")]
    public string? Result { get; set; }

    [Display(Name = "ثبت‌کننده نتیجه")]
    public int? ResultByUserId { get; set; }
    public AppUser? ResultByUser { get; set; }

    [Display(Name = "زمان ثبت نتیجه")]
    public DateTime? ResultAt { get; set; }

    [Display(Name = "وضعیت")]
    public string Status { get; set; } = "در انتظار انجام";

    [Display(Name = "تاریخ تماس بعدی")]
    public DateTime? NextFollowUpDate { get; set; }

    [Display(Name = "قطع فالواپ")]
    public bool IsStopped { get; set; } = false;

    [Display(Name = "زمان قطع فالواپ")]
    public DateTime? StoppedAt { get; set; }

    [Display(Name = "کاربر قطع‌کننده فالواپ")]
    public int? StoppedByUserId { get; set; }

    [Display(Name = "توضیحات")]
    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<PrescriptionRequest> PrescriptionRequests { get; set; } = new List<PrescriptionRequest>();
}
