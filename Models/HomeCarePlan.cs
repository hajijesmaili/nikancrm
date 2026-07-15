using System.ComponentModel.DataAnnotations;

namespace NikanCRM.Models;

public class HomeCarePlan
{
    public int Id { get; set; }

    [Required(ErrorMessage = "انتخاب بیمار الزامی است")]
    [Display(Name = "بیمار")]
    public int PatientId { get; set; }
    public Patient? Patient { get; set; }

    [Display(Name = "مسیر درمان / ارجاع مرتبط")]
    public int? PatientReferralId { get; set; }
    public PatientReferral? PatientReferral { get; set; }

    [Required(ErrorMessage = "نوع مراقبت الزامی است")]
    [Display(Name = "نوع مراقبت در منزل")]
    public string HomeCareType { get; set; } = "مراقبت در منزل";

    [Required(ErrorMessage = "نام شرکت هوم‌کر الزامی است")]
    [Display(Name = "شرکت هوم‌کر")]
    public string CompanyName { get; set; } = string.Empty;

    [Required(ErrorMessage = "نام پرستار الزامی است")]
    [Display(Name = "نام پرستار")]
    public string NurseName { get; set; } = string.Empty;

    [Display(Name = "شماره تماس پرستار")]
    public string? NursePhone { get; set; }

    [Display(Name = "مسئول داخلی راهبری")]
    public int? ResponsibleUserId { get; set; }
    public AppUser? ResponsibleUser { get; set; }

    [Display(Name = "تاریخ شروع")]
    public DateTime StartDate { get; set; } = DateTime.Now;

    [Display(Name = "تاریخ پایان")]
    public DateTime? EndDate { get; set; }

    [Display(Name = "تناوب مراجعه")]
    public string? VisitFrequency { get; set; }

    [Display(Name = "وضعیت")]
    public string Status { get; set; } = "در انتظار شروع";

    [Display(Name = "اولویت")]
    public string Priority { get; set; } = "عادی";

    [Display(Name = "شرح نیاز بیمار")]
    public string? CareNeeds { get; set; }

    [Display(Name = "تجهیزات موردنیاز")]
    public string? RequiredEquipment { get; set; }

    [Display(Name = "داروها")]
    public string? Medications { get; set; }

    [Display(Name = "هشدارها")]
    public string? Warnings { get; set; }

    [Display(Name = "توضیحات")]
    public string? Description { get; set; }

    [Display(Name = "نتیجه / جمع‌بندی")]
    public string? Result { get; set; }

    [Display(Name = "ثبت‌کننده")]
    public int? CreatedByUserId { get; set; }
    public AppUser? CreatedByUser { get; set; }

    [Display(Name = "تاریخ ثبت")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<HomeCareVisit> Visits { get; set; } = new List<HomeCareVisit>();

    public string DisplayTitle => $"{HomeCareType} - {CompanyName}";
}
