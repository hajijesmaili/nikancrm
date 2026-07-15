using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NikanCRM.Models;

public class Doctor
{
    public int Id { get; set; }

    [Required(ErrorMessage = "نام پزشک الزامی است")]
    [Display(Name = "نام پزشک")]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "تخصص")]
    public string? Specialty { get; set; }

    [Display(Name = "موبایل")]
    public string? Mobile { get; set; }

    [Display(Name = "فعال")]
    public bool IsActive { get; set; } = true;

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    [NotMapped]
    public string FullNameWithNationalCode => string.IsNullOrWhiteSpace(Specialty) ? FullName : $"{FullName} ({Specialty})";

}
