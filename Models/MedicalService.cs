using System.ComponentModel.DataAnnotations;

namespace NikanCRM.Models;

public class MedicalService
{
    public int Id { get; set; }

    [Required(ErrorMessage = "نام خدمت الزامی است")]
    [Display(Name = "نام خدمت")]
    public string Title { get; set; } = string.Empty;

    [Display(Name = "هزینه (ریال)")]
    public decimal Price { get; set; }

    [Display(Name = "مدت زمان - دقیقه")]
    public int DurationMinutes { get; set; }

    [Display(Name = "توضیحات")]
    public string? Description { get; set; }

    [Display(Name = "فعال")]
    public bool IsActive { get; set; } = true;

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
