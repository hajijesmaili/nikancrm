namespace NikanCRM.Models;

public static class AppRole
{
    public const string Admin = "Admin";
    public const string TreatmentManager = "TreatmentManager";
    public const string CareCoordinator = "CareCoordinator";
    public const string Reception = "Reception";
    public const string Doctor = "Doctor";
    public const string FollowUpExpert = "FollowUpExpert";
    public const string Finance = "Finance";
    public const string HomeCareCompany = "HomeCareCompany";
    public const string HomeCareNurse = "HomeCareNurse";
    public const string HospitalPhysicianAssistant = "HospitalPhysicianAssistant";
    public const string SpeechTherapist = "SpeechTherapist";
    public const string NeuromodulationExpert = "NeuromodulationExpert";
    public const string ServiceExpert = "ServiceExpert";
    public const string Viewer = "Viewer";

    public static IReadOnlyList<RoleItem> All { get; } = new List<RoleItem>
    {
        new(Admin, "مدیر سیستم"),
        new(TreatmentManager, "مدیر درمان"),
        new(CareCoordinator, "راهبر درمان"),
        new(Reception, "پذیرش"),
        new(Doctor, "پزشک"),
        new(FollowUpExpert, "کارشناس فالواپ"),
        new(Finance, "مسئول مالی"),
        new(HomeCareCompany, "شرکت هوم‌کر"),
        new(HomeCareNurse, "پرستار هوم‌کر"),
        new(HospitalPhysicianAssistant, "دستیار پزشک بیمارستان"),
        new(SpeechTherapist, "گفتاردرمان"),
        new(NeuromodulationExpert, "کارشناس نورومدولیشن"),
        new(ServiceExpert, "کارشناس خدمت"),
        new(Viewer, "مشاهده‌گر")
    };

    public static string DisplayName(string? role)
    {
        if (string.IsNullOrWhiteSpace(role)) return "کاربر";
        return All.FirstOrDefault(x => x.Value == role)?.Title ?? role;
    }

    public static bool IsManagement(string? role) => role is Admin or TreatmentManager;

    public static bool IsCareOperational(string? role) => role is Admin or TreatmentManager or CareCoordinator or Reception or Doctor or FollowUpExpert or HomeCareCompany or HomeCareNurse or HospitalPhysicianAssistant or SpeechTherapist or NeuromodulationExpert or ServiceExpert;

    public static bool IsServiceProvider(string? role) => role is HomeCareNurse or SpeechTherapist or NeuromodulationExpert or ServiceExpert;

    public static IReadOnlyList<string> DefaultServiceDomainsForRole(string? role) => role switch
    {
        SpeechTherapist => new[] { "گفتاردرمانی" },
        NeuromodulationExpert => new[] { "نورومدولیشن" },
        HomeCareNurse => new[] { "هوم‌کر" },
        _ => Array.Empty<string>()
    };

    public static string? ServiceScopeForRole(string? role) => DefaultServiceDomainsForRole(role).FirstOrDefault();
}

public record RoleItem(string Value, string Title);
