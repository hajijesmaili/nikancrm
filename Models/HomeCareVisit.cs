using System.ComponentModel.DataAnnotations;

namespace NikanCRM.Models;

public class HomeCareVisit
{
    public int Id { get; set; }

    [Display(Name = "برنامه هوم‌کر")]
    public int HomeCarePlanId { get; set; }
    public HomeCarePlan? HomeCarePlan { get; set; }

    [Display(Name = "تاریخ مراجعه / تماس")]
    public DateTime VisitDate { get; set; } = DateTime.Now;

    [Display(Name = "نوع ثبت")]
    public string VisitType { get; set; } = "مراجعه حضوری";

    [Display(Name = "وضعیت")]
    public string Status { get; set; } = "انجام شد";

    [Display(Name = "شرکت ارائه‌دهنده")]
    public string? VisitCompanyName { get; set; }

    [Display(Name = "پرستار این مراجعه")]
    public int? NurseUserId { get; set; }
    public AppUser? NurseUser { get; set; }

    [Display(Name = "نام پرستار در این مراجعه")]
    public string? VisitNurseName { get; set; }

    [Display(Name = "فشار خون سیستول")]
    public int? SystolicBloodPressure { get; set; }

    [Display(Name = "فشار خون دیاستول")]
    public int? DiastolicBloodPressure { get; set; }

    [Display(Name = "نبض")]
    public int? Pulse { get; set; }

    [Display(Name = "تب / دما")]
    public decimal? Temperature { get; set; }

    [Display(Name = "اکسیژن خون")]
    public int? OxygenSaturation { get; set; }

    [Display(Name = "قند خون")]
    public int? BloodSugar { get; set; }

    [Display(Name = "سطح درد")]
    public int? PainLevel { get; set; }

    [Display(Name = "سطح هوشیاری")]
    public string? ConsciousnessLevel { get; set; }

    [Display(Name = "وضعیت زخم")]
    public string? WoundStatus { get; set; }

    [Display(Name = "گزارش پرستار")]
    public string? NurseReport { get; set; }

    [Display(Name = "نیاز به بررسی پزشک")]
    public bool NeedDoctorReview { get; set; } = true;


    [Display(Name = "فوریت گزارش")]
    public string ReportPriority { get; set; } = "عادی";

    [Display(Name = "وضعیت بررسی پزشک")]
    public string PhysicianReviewStatus { get; set; } = "در انتظار بررسی پزشک";

    [Display(Name = "پزشک بررسی‌کننده")]
    public int? PhysicianUserId { get; set; }
    public AppUser? PhysicianUser { get; set; }

    [Display(Name = "دستور پزشک")]
    public string? PhysicianOrderText { get; set; }

    [Display(Name = "زمان بررسی پزشک")]
    public DateTime? PhysicianReviewedAt { get; set; }

    [Display(Name = "مشاهده‌کننده دستور")]
    public int? OrderSeenByUserId { get; set; }
    public AppUser? OrderSeenByUser { get; set; }

    [Display(Name = "زمان مشاهده دستور")]
    public DateTime? OrderSeenAt { get; set; }

    [Display(Name = "توضیحات")]
    public string? Description { get; set; }

    [Display(Name = "ثبت‌کننده")]
    public int? CreatedByUserId { get; set; }
    public AppUser? CreatedByUser { get; set; }

    [Display(Name = "تاریخ ثبت")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
