using System.ComponentModel.DataAnnotations;

namespace NikanCRM.Models;

public class PatientMedicalHistory
{
    public int Id { get; set; }

    [Display(Name = "بیمار")]
    public int PatientId { get; set; }
    public Patient? Patient { get; set; }

    [Display(Name = "شکایت اصلی")]
    public string? ChiefComplaint { get; set; }

    [Display(Name = "شرح حال بیماری فعلی")]
    public string? PresentIllness { get; set; }

    [Display(Name = "سوابق بیماری قبلی")]
    public string? PastMedicalHistory { get; set; }

    [Display(Name = "داروهای مصرفی")]
    public string? Medications { get; set; }

    [Display(Name = "حساسیت دارویی")]
    public string? Allergies { get; set; }

    [Display(Name = "سابقه جراحی")]
    public string? SurgicalHistory { get; set; }

    [Display(Name = "یادداشت پزشک")]
    public string? DoctorNote { get; set; }

    [Display(Name = "تاریخ ویرایش")]
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}
