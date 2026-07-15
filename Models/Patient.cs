using System.ComponentModel.DataAnnotations;

namespace NikanCRM.Models;

public class Patient
{
    public int Id { get; set; }

    [Required(ErrorMessage = "نام الزامی است")]
    [Display(Name = "نام")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "نام خانوادگی الزامی است")]
    [Display(Name = "نام خانوادگی")]
    public string LastName { get; set; } = string.Empty;

    [Display(Name = "کد ملی")]
    public string? NationalCode { get; set; }

    [Display(Name = "موبایل")]
    public string? Mobile { get; set; }

    [Display(Name = "شماره ترجیحی فالواپ")]
    public string? FollowUpPreferredMobile { get; set; }

    [Display(Name = "نام پاسخ‌دهنده فالواپ")]
    public string? FollowUpContactName { get; set; }

    [Display(Name = "نسبت پاسخ‌دهنده فالواپ")]
    public string? FollowUpContactRelation { get; set; }

    [Display(Name = "جنسیت")]
    public string? Gender { get; set; }

    [Display(Name = "تاریخ تولد")]
    [DataType(DataType.Date)]
    public DateTime? BirthDate { get; set; }

    [Display(Name = "آدرس منزل")]
    public string? Address { get; set; }

    [Display(Name = "لوکیشن منزل")]
    public string? HomeLocationUrl { get; set; }

    [Display(Name = "توضیحات / خلاصه پرونده")]
    public string? Description { get; set; }

    [Display(Name = "منبع ورود")]
    public string EntrySource { get; set; } = "تماس مستقیم";

    [Display(Name = "معرف")]
    public int? ReferrerId { get; set; }
    public Referrer? Referrer { get; set; }

    [Display(Name = "وضعیت کلی راهبری")]
    public string NavigationStatus { get; set; } = "جدید";

    [Display(Name = "مسئول اصلی راهبری")]
    public int? NavigatorUserId { get; set; }
    public AppUser? NavigatorUser { get; set; }

    [Display(Name = "پرونده بسته شده؟")]
    public bool IsClosed { get; set; } = false;

    [Display(Name = "تاریخ بستن پرونده")]
    public DateTime? ClosedAt { get; set; }

    [Display(Name = "نتیجه نهایی")]
    public string? FinalResult { get; set; }

    [Display(Name = "علت بستن پرونده")]
    public string? CloseReason { get; set; }

    [Display(Name = "بیمار IPD / غیرایرانی")]
    public bool IsIPD { get; set; } = false;

    [Display(Name = "بایگانی شده؟")]
    public bool IsArchived { get; set; } = false;

    [Display(Name = "تاریخ بایگانی")]
    public DateTime? ArchivedAt { get; set; }

    [Display(Name = "کاربر بایگانی کننده")]
    public int? ArchivedByUserId { get; set; }
    public AppUser? ArchivedByUser { get; set; }

    [Display(Name = "تاریخ ثبت")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<FollowUp> FollowUps { get; set; } = new List<FollowUp>();
    public ICollection<PatientHospitalization> Hospitalizations { get; set; } = new List<PatientHospitalization>();
    public ICollection<PatientServiceRecord> ServiceRecords { get; set; } = new List<PatientServiceRecord>();
    public PatientMedicalHistory? MedicalHistory { get; set; }
    public ICollection<PatientLabTest> LabTests { get; set; } = new List<PatientLabTest>();
    public ICollection<PatientReferral> Referrals { get; set; } = new List<PatientReferral>();
    public ICollection<HomeCarePlan> HomeCarePlans { get; set; } = new List<HomeCarePlan>();
    public ICollection<PatientFile> Files { get; set; } = new List<PatientFile>();
    public ICollection<ActivityLog> ActivityLogs { get; set; } = new List<ActivityLog>();
    public ICollection<PatientContact> Contacts { get; set; } = new List<PatientContact>();
    public ICollection<ReferrerPayment> ReferrerPayments { get; set; } = new List<ReferrerPayment>();
    public ICollection<PrescriptionRequest> PrescriptionRequests { get; set; } = new List<PrescriptionRequest>();

    public string FullName => $"{FirstName} {LastName}";

    public string FullNameWithNationalCode => string.IsNullOrWhiteSpace(NationalCode)
        ? FullName
        : $"{FullName} ({NationalCode})";
}
