using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace NikanCRM.ViewModels;

public class PublicPrescriptionRequestViewModel
{
    [Display(Name = "نام بیمار")]
    [StringLength(80, ErrorMessage = "نام بیمار بیش از حد طولانی است")]
    public string? PatientFirstName { get; set; }

    [Display(Name = "نام خانوادگی بیمار")]
    [StringLength(80, ErrorMessage = "نام خانوادگی بیمار بیش از حد طولانی است")]
    public string? PatientLastName { get; set; }

    [Required(ErrorMessage = "کد ملی بیمار الزامی است")]
    [Display(Name = "کد ملی بیمار")]
    [StringLength(20, ErrorMessage = "کد ملی معتبر نیست")]
    public string PatientNationalCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "شماره موبایل بیمار الزامی است")]
    [Display(Name = "موبایل بیمار")]
    [StringLength(20, ErrorMessage = "شماره موبایل معتبر نیست")]
    public string PatientMobile { get; set; } = string.Empty;

    [Required(ErrorMessage = "نوع بیمه الزامی است")]
    [Display(Name = "نوع بیمه")]
    [StringLength(100, ErrorMessage = "نوع بیمه بیش از حد طولانی است")]
    public string InsuranceType { get; set; } = string.Empty;

    [Display(Name = "عنوان بیمه")]
    [StringLength(120, ErrorMessage = "عنوان بیمه بیش از حد طولانی است")]
    public string? InsuranceOtherTitle { get; set; }

    [Display(Name = "درخواست را همراه بیمار ثبت می‌کند؟")]
    public bool IsCompanionRequest { get; set; }

    [Display(Name = "نام همراه")]
    [StringLength(120, ErrorMessage = "نام همراه بیش از حد طولانی است")]
    public string? CompanionName { get; set; }

    [Display(Name = "موبایل همراه")]
    [StringLength(20, ErrorMessage = "شماره موبایل همراه معتبر نیست")]
    public string? CompanionMobile { get; set; }

    [Display(Name = "نسبت با بیمار")]
    [StringLength(50, ErrorMessage = "نسبت بیش از حد طولانی است")]
    public string? CompanionRelation { get; set; }

    [Display(Name = "شماره پیگیری کارت به کارت")]
    [StringLength(80, ErrorMessage = "شماره پیگیری بیش از حد طولانی است")]
    public string? PaymentTrackingNumber { get; set; }

    [Display(Name = "تصویر فیش کارت به کارت")]
    public IFormFile? PaymentReceiptFile { get; set; }

    [Display(Name = "تصاویر و مدارک نسخه")]
    public List<IFormFile>? PrescriptionFiles { get; set; }

    [Display(Name = "توضیحات نسخه / داروها / کاردکس")]
    [StringLength(2500, ErrorMessage = "توضیحات نباید بیشتر از ۲۵۰۰ کاراکتر باشد")]
    public string? RequestDescription { get; set; }

    // Security fields
    public string? Website { get; set; }
    public long FormRenderedAtTicks { get; set; }

    public decimal DefaultAmount { get; set; }
    public string? DestinationCardNumber { get; set; }
    public string? PaymentBankName { get; set; }
    public string? PaymentAccountOwner { get; set; }
    public string? PaymentIban { get; set; }
    public string? PaymentAccountNumber { get; set; }
    public string? PaymentGuideText { get; set; }
}
