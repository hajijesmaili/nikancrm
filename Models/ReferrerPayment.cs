using System.ComponentModel.DataAnnotations;

namespace NikanCRM.Models;

public class ReferrerPayment
{
    public int Id { get; set; }
    [Display(Name = "معرف")]
    public int ReferrerId { get; set; }
    public Referrer? Referrer { get; set; }
    [Display(Name = "بیمار")]
    public int PatientId { get; set; }
    public Patient? Patient { get; set; }
    [Display(Name = "بستری مرتبط")]
    public int? PatientHospitalizationId { get; set; }
    public PatientHospitalization? PatientHospitalization { get; set; }
    [Display(Name = "علت پرداخت")]
    public string PaymentReason { get; set; } = "ارجاع بیمار";
    [Display(Name = "مبلغ (ریال)")]
    public decimal Amount { get; set; }
    [Display(Name = "تاریخ پرداخت")]
    public DateTime? PaymentDate { get; set; }
    [Display(Name = "بانک")]
    public string? BankName { get; set; }
    [Display(Name = "کد رهگیری")]
    public string? TrackingCode { get; set; }
    [Display(Name = "وضعیت")]
    public string Status { get; set; } = "در انتظار پرداخت";
    [Display(Name = "توضیحات")]
    public string? Description { get; set; }
    [Display(Name = "ثبت‌کننده")]
    public int? CreatedByUserId { get; set; }
    public AppUser? CreatedByUser { get; set; }
    [Display(Name = "تاریخ ثبت")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
