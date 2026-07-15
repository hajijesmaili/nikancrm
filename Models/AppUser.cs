using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NikanCRM.Models;

public class AppUser
{
    public int Id { get; set; }

    [Required(ErrorMessage = "نام کاربر الزامی است")]
    [Display(Name = "نام و نام خانوادگی")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "نام کاربری الزامی است")]
    [Display(Name = "نام کاربری")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "رمز عبور الزامی است")]
    [Display(Name = "رمز عبور")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "شماره موبایل")]
    public string? Mobile { get; set; }

    [Display(Name = "نقش")]
    public string Role { get; set; } = AppRole.Viewer;

    [Display(Name = "حوزه‌های خدمات مجاز")]
    public string? ServiceDomains { get; set; }

    [Display(Name = "محدوده بیمارستان")]
    public string? HospitalScope { get; set; }

    [Display(Name = "شرکت هوم‌کر مرتبط")]
    public string? HomeCareCompanyName { get; set; }

    public string RoleDisplay => AppRole.DisplayName(Role);

    public IReadOnlyList<string> ServiceDomainList => string.IsNullOrWhiteSpace(ServiceDomains)
        ? Array.Empty<string>()
        : ServiceDomains.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(x => !string.Equals(x, "on", StringComparison.OrdinalIgnoreCase) && !string.Equals(x, "true", StringComparison.OrdinalIgnoreCase))
            .ToArray();

    public string ServiceDomainsDisplay => ServiceDomainList.Any() ? string.Join("، ", ServiceDomainList) : "-";

    public IReadOnlyList<string> HospitalScopeList => string.IsNullOrWhiteSpace(HospitalScope)
        ? Array.Empty<string>()
        : HospitalScope.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(x => !string.Equals(x, "on", StringComparison.OrdinalIgnoreCase) && !string.Equals(x, "true", StringComparison.OrdinalIgnoreCase))
            .ToArray();

    public string HospitalScopeDisplay => HospitalScopeList.Any() ? string.Join("، ", HospitalScopeList) : "همه بیمارستان‌ها";

    public string HomeCareCompanyDisplay => string.IsNullOrWhiteSpace(HomeCareCompanyName) ? "-" : HomeCareCompanyName;

    [Display(Name = "عکس پروفایل")]
    public string ProfileImagePath { get; set; } = "/images/default-avatar.svg";

    [Display(Name = "فعال باشد؟")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "تاریخ ثبت")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [NotMapped]
    public string FullNameWithNationalCode => string.IsNullOrWhiteSpace(Mobile) ? FullName : $"{FullName} ({Mobile})";

}
