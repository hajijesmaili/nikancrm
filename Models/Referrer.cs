using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NikanCRM.Models;

public class Referrer
{
    public int Id { get; set; }
    [Required(ErrorMessage = "نام معرف الزامی است")]
    [Display(Name = "نام معرف / منبع")]
    public string FullName { get; set; } = string.Empty;
    [Display(Name = "نوع معرف")]
    public string ReferrerType { get; set; } = "شخص";
    [Display(Name = "شماره تماس")]
    public string? Mobile { get; set; }
    [Display(Name = "نام بانک")]
    public string? BankName { get; set; }
    [Display(Name = "شماره کارت / شبا")]
    public string? BankAccountNumber { get; set; }
    [Display(Name = "قابل پرداخت؟")]
    public bool IsPayable { get; set; } = true;
    [Display(Name = "فعال باشد؟")]
    public bool IsActive { get; set; } = true;
    [Display(Name = "توضیحات")]
    public string? Description { get; set; }
    [Display(Name = "تاریخ ثبت")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<ReferrerPayment> Payments { get; set; } = new List<ReferrerPayment>();

    [NotMapped]
    public string FullNameWithNationalCode => string.IsNullOrWhiteSpace(Mobile) ? FullName : $"{FullName} ({Mobile})";

}
