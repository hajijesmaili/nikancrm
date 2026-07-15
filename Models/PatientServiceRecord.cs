using System.ComponentModel.DataAnnotations;

namespace NikanCRM.Models;

public class PatientServiceRecord
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "بیمار نامعتبر است")]
    [Display(Name = "بیمار")]
    public int PatientId { get; set; }
    public Patient? Patient { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "خدمت را انتخاب کنید")]
    [Display(Name = "خدمت")]
    public int MedicalServiceId { get; set; }
    public MedicalService? MedicalService { get; set; }

    [Display(Name = "ارجاع مرتبط")]
    public int? PatientReferralId { get; set; }
    public PatientReferral? PatientReferral { get; set; }

    [Display(Name = "تاریخ انجام خدمت")]
    [DataType(DataType.DateTime)]
    public DateTime ServiceDate { get; set; } = DateTime.Now;

    [Display(Name = "وضعیت")]
    public string Status { get; set; } = "انجام شده";

    [Display(Name = "مبلغ (ریال)")]
    public decimal? Price { get; set; }

    [Display(Name = "نتیجه / گزارش خدمت")]
    public string? Result { get; set; }

    [Display(Name = "توضیحات")]
    public string? Description { get; set; }

    [Display(Name = "ارائه‌دهنده خدمت")]
    public string? ServiceProviderName { get; set; }

    // Nullable for backward compatibility with old service records.
    // New records are still validated as required in PatientServicesController.
    [Display(Name = "محل انجام خدمت")]
    public string? ServiceLocation { get; set; }

    [Display(Name = "توضیح محل خدمت")]
    public string? ServiceLocationOther { get; set; }

    [Display(Name = "نام پرستار خصوصی")]
    public string? PrivateNurseName { get; set; }

    [Display(Name = "موبایل پرستار خصوصی")]
    public string? PrivateNurseMobile { get; set; }

    [Display(Name = "شیفت پرستار")]
    public string? PrivateNurseShift { get; set; }

    [Display(Name = "تاریخ شروع خدمت پرستار")]
    public DateTime? PrivateNurseStartDate { get; set; }

    [Display(Name = "تاریخ پایان خدمت پرستار")]
    public DateTime? PrivateNurseEndDate { get; set; }

    [Display(Name = "مبلغ توافقی پرستار خصوصی")]
    public decimal? PrivateNurseAgreedAmount { get; set; }

    [Display(Name = "خدمت تکرارشونده")]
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

    [Display(Name = "شماره جلسه")]
    public int? SessionNumber { get; set; }

    [Display(Name = "تعداد کل جلسات")]
    public int? TotalSessions { get; set; }

    public string SessionDisplay => SessionNumber.HasValue && TotalSessions.HasValue
        ? $"جلسه {SessionNumber} از {TotalSessions}"
        : string.Empty;

    [Display(Name = "ثبت کننده")]
    public string? CreatedBy { get; set; }

    [Display(Name = "تاریخ ثبت")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
