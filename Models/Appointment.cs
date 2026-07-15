using System.ComponentModel.DataAnnotations;

namespace NikanCRM.Models;

public class Appointment
{
    public int Id { get; set; }

    [Required(ErrorMessage = "انتخاب بیمار الزامی است")]
    [Display(Name = "بیمار")]
    public int PatientId { get; set; }
    public Patient? Patient { get; set; }

    [Required(ErrorMessage = "انتخاب پزشک الزامی است")]
    [Display(Name = "پزشک")]
    public int DoctorId { get; set; }
    public Doctor? Doctor { get; set; }

    [Required(ErrorMessage = "انتخاب خدمت الزامی است")]
    [Display(Name = "خدمت")]
    public int MedicalServiceId { get; set; }
    public MedicalService? MedicalService { get; set; }

    [Required(ErrorMessage = "تاریخ نوبت الزامی است")]
    [Display(Name = "تاریخ و ساعت نوبت")]
    public DateTime AppointmentDate { get; set; } = DateTime.Now;

    [Display(Name = "وضعیت")]
    public string Status { get; set; } = "در انتظار مراجعه";

    [Display(Name = "توضیحات")]
    public string? Description { get; set; }

    [Display(Name = "تاریخ ثبت")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
