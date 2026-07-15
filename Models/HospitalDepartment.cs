using System.ComponentModel.DataAnnotations;

namespace NikanCRM.Models;

public class HospitalDepartment
{
    public int Id { get; set; }

    [Required(ErrorMessage = "انتخاب بیمارستان الزامی است")]
    [Display(Name = "بیمارستان")]
    public int HospitalOptionId { get; set; }
    public SettingOption? HospitalOption { get; set; }

    [Required(ErrorMessage = "نام بخش الزامی است")]
    [Display(Name = "نام بخش")]
    public string Title { get; set; } = string.Empty;

    [Display(Name = "ترتیب نمایش")]
    public int SortOrder { get; set; } = 100;

    [Display(Name = "فعال")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "توضیحات")]
    public string? Description { get; set; }

    [Display(Name = "تاریخ ثبت")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
