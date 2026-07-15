using System.ComponentModel.DataAnnotations;

namespace NikanCRM.Models;

public class PrescriptionRequest
{
    public int Id { get; set; }

    [Display(Name = "شماره نسخه")]
    public string? PrescriptionNumber { get; set; }

    [Display(Name = "وضعیت استاندارد نسخه")]
    public PrescriptionStatus PrescriptionStatus { get; set; } = PrescriptionStatus.Draft;

    [Display(Name = "وضعیت استاندارد پیامک")]
    public PrescriptionSmsStatus PrescriptionSmsStatus { get; set; } = PrescriptionSmsStatus.NotSent;

    [Display(Name = "توکن امن مشاهده نسخه")]
    public string? PublicViewToken { get; set; }

    [Display(Name = "تاریخ انقضای لینک نسخه")]
    public DateTime? PublicViewTokenExpiresAt { get; set; }

    [Display(Name = "توکن نسخه ابطال شده است")]
    public bool IsPublicViewTokenRevoked { get; set; } = false;

    [Display(Name = "حذف شده/آرشیو شده")]
    public bool IsDeleted { get; set; } = false;

    [Display(Name = "تاریخ آرشیو")]
    public DateTime? DeletedAt { get; set; }

    [Display(Name = "کاربر آرشیوکننده")]
    public int? DeletedByUserId { get; set; }
    public AppUser? DeletedByUser { get; set; }

    public List<PrescriptionSmsLog> SmsLogs { get; set; } = new();
    public List<PrescriptionRequestAttachment> Attachments { get; set; } = new();

    [Required(ErrorMessage = "انتخاب بیمار الزامی است")]
    [Display(Name = "بیمار")]
    public int PatientId { get; set; }
    public Patient? Patient { get; set; }

    [Display(Name = "فالواپ مرتبط")]
    public int? FollowUpId { get; set; }
    public FollowUp? FollowUp { get; set; }

    [Display(Name = "گزارش هوم‌کر مرتبط")]
    public int? HomeCareVisitId { get; set; }
    public HomeCareVisit? HomeCareVisit { get; set; }

    [Display(Name = "خدمت مبنای تعرفه")]
    public int? MedicalServiceId { get; set; }
    public MedicalService? MedicalService { get; set; }

    [Display(Name = "پزشک نسخه‌نویس")]
    public int? DoctorId { get; set; }
    public Doctor? Doctor { get; set; }

    [Display(Name = "ثبت‌کننده درخواست")]
    public int? RequestedByUserId { get; set; }
    public AppUser? RequestedByUser { get; set; }

    [Display(Name = "ثبت‌کننده نسخه")]
    public int? PrescribedByUserId { get; set; }
    public AppUser? PrescribedByUser { get; set; }

    [Display(Name = "عنوان درخواست")]
    public string Title { get; set; } = "درخواست نسخه";

    [Display(Name = "منبع درخواست")]
    public string RequestSource { get; set; } = "پرونده بیمار";

    [Display(Name = "درخواست عمومی / همراه بیمار")]
    public bool IsExternalRequest { get; set; } = false;

    [Display(Name = "نام همراه / ثبت‌کننده عمومی")]
    public string? CompanionName { get; set; }

    [Display(Name = "موبایل همراه")]
    public string? CompanionMobile { get; set; }

    [Display(Name = "نسبت همراه با بیمار")]
    public string? CompanionRelation { get; set; }

    [Display(Name = "کد پیگیری درخواست عمومی")]
    public string? ExternalRequestToken { get; set; }

    [Display(Name = "IP ثبت درخواست عمومی")]
    public string? ExternalRequestIpAddress { get; set; }

    [Display(Name = "مرورگر ثبت درخواست عمومی")]
    public string? ExternalRequestUserAgent { get; set; }

    [Display(Name = "تاریخ بررسی درخواست عمومی")]
    public DateTime? ExternalReviewedAt { get; set; }

    [Display(Name = "کاربر بررسی‌کننده درخواست عمومی")]
    public int? ExternalReviewedByUserId { get; set; }
    public AppUser? ExternalReviewedByUser { get; set; }

    [Display(Name = "وضعیت")]
    public string Status { get; set; } = "ثبت درخواست";

    [Display(Name = "اولویت")]
    public string Priority { get; set; } = "عادی";

    [Display(Name = "تاریخ درخواست")]
    public DateTime RequestDate { get; set; } = DateTime.Now;

    [Display(Name = "توضیحات درخواست")]
    public string? RequestDescription { get; set; }

    [Display(Name = "نوع بیمه")]
    public string? InsuranceType { get; set; }

    [Display(Name = "عنوان بیمه سایر")]
    public string? InsuranceOtherTitle { get; set; }

    [Display(Name = "مبلغ")]
    public decimal Amount { get; set; }

    [Display(Name = "روش پرداخت")]
    public string PaymentMethod { get; set; } = "کارت به کارت";

    [Display(Name = "وضعیت پرداخت")]
    public string PaymentStatus { get; set; } = "در انتظار پرداخت";

    [Display(Name = "شماره کارت مقصد")]
    public string? DestinationCardNumber { get; set; }

    [Display(Name = "شماره پیگیری پرداخت")]
    public string? PaymentTrackingNumber { get; set; }

    [Display(Name = "نام فایل فیش پرداخت")]
    public string? PaymentReceiptFileName { get; set; }

    [Display(Name = "مسیر فایل فیش پرداخت")]
    public string? PaymentReceiptFilePath { get; set; }

    [Display(Name = "نوع فایل فیش پرداخت")]
    public string? PaymentReceiptContentType { get; set; }

    [Display(Name = "حجم فایل فیش پرداخت")]
    public long? PaymentReceiptFileSize { get; set; }

    [Display(Name = "تاریخ پرداخت")]

    public DateTime? PaymentDate { get; set; }

    [Display(Name = "توضیحات مالی")]
    public string? PaymentDescription { get; set; }

    [Display(Name = "وضعیت مالی")]
    public string FinancialAdjustmentType { get; set; } = "دریافت کامل";

    [Display(Name = "مبلغ تخفیف")]
    public decimal? DiscountAmount { get; set; }

    [Display(Name = "دلیل تخفیف / رایگان")]
    public string? FinancialAdjustmentReason { get; set; }

    [Display(Name = "ثبت‌کننده تصمیم مالی")]
    public int? FinancialHandledByUserId { get; set; }
    public AppUser? FinancialHandledByUser { get; set; }

    [Display(Name = "تاریخ تصمیم مالی")]
    public DateTime? FinancialHandledAt { get; set; }

    [Display(Name = "کد رهگیری نسخه")]
    public string? PrescriptionTrackingCode { get; set; }

    [Display(Name = "تاریخ ثبت نسخه")]
    public DateTime? PrescribedAt { get; set; }

    [Display(Name = "توضیحات پزشک")]
    public string? DoctorNote { get; set; }

    [Display(Name = "وضعیت پیامک")]
    public string SmsStatus { get; set; } = "ارسال نشده";

    [Display(Name = "تاریخ ارسال پیامک")]
    public DateTime? SmsSentAt { get; set; }

    [Display(Name = "متن پیامک")]
    public string? SmsText { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? UpdatedAt { get; set; }
}
