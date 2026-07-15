using System.ComponentModel.DataAnnotations;

namespace NikanCRM.Models;

public class PatientHospitalization
{
    public int Id { get; set; }

    [Required(ErrorMessage = "انتخاب بیمار الزامی است")]
    [Display(Name = "بیمار")]
    public int PatientId { get; set; }
    public Patient? Patient { get; set; }

    [Display(Name = "معرف این بستری")]
    public int? ReferrerId { get; set; }
    public Referrer? Referrer { get; set; }

    [Display(Name = "منبع ورود این بستری")]
    public string? EntrySource { get; set; }

    [Display(Name = "توضیحات معرف بستری")]
    public string? ReferrerDescription { get; set; }

    [Required(ErrorMessage = "نام بیمارستان الزامی است")]
    [Display(Name = "نام بیمارستان")]
    public string HospitalName { get; set; } = string.Empty;

    [Display(Name = "بخش بستری")]
    public string? WardName { get; set; }

    [Display(Name = "علت بستری")]
    public string? Reason { get; set; }

    [Display(Name = "تاریخ بستری")]
    [DataType(DataType.Date)]
    public DateTime? AdmissionDate { get; set; }

    [Display(Name = "تاریخ ترخیص")]
    [DataType(DataType.Date)]
    public DateTime? DischargeDate { get; set; }

    [Required(ErrorMessage = "انتخاب پزشک معالج الزامی است")]
    [Display(Name = "پزشک معالج")]
    public int DoctorId { get; set; }
    public Doctor? Doctor { get; set; }

    [Display(Name = "تشخیص نهایی")]
    public string? FinalDiagnosis { get; set; }

    [Display(Name = "وضعیت")]
    public string Status { get; set; } = "در حال بستری";

    [Display(Name = "توضیحات")]
    public string? Description { get; set; }

    [Display(Name = "تاریخ ثبت")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
