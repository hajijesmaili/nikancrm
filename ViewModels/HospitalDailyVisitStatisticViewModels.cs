using System.ComponentModel.DataAnnotations;
using NikanCRM.Models;

namespace NikanCRM.ViewModels;

public class HospitalDailyVisitEditViewModel
{
    public int? Id { get; set; }
    [Required(ErrorMessage = "انتخاب بیمارستان الزامی است")] public int HospitalOptionId { get; set; }
    [Required] public DateTime VisitDate { get; set; } = DateTime.Today;
    public int? DoctorId { get; set; }
    [MaxLength(1000)] public string? Notes { get; set; }
    [Range(0,10000, ErrorMessage = "تعداد بیماران دارای پرستار خصوصی نامعتبر است")] public int PrivateNursePatientCount { get; set; }
    public List<HospitalDepartmentVisitInput> Departments { get; set; } = new();
}
public class HospitalDepartmentVisitInput
{
    public int HospitalDepartmentId { get; set; }
    public string DepartmentTitle { get; set; } = "";
    [Range(0,10000)] public int VisitedPatientCount { get; set; }
}

public class HospitalVisitDashboardViewModel
{
    public DateTime Today { get; set; } = DateTime.Today;
    public List<HospitalDailyVisitStatistic> Records { get; set; } = new();
    public List<SettingOption> AllowedHospitals { get; set; } = new();
    public int TodayRegisteredHospitals { get; set; }
    public int TodayUnregisteredHospitals { get; set; }
    public int TodayTotalVisits { get; set; }
    public int YesterdayTotalVisits { get; set; }
    public int TodayDoctorsCount { get; set; }
    public int TodayDepartmentsCount { get; set; }
    public int TodayPrivateNursePatients { get; set; }
    public List<HospitalVisitDashboardHospitalRow> TodayHospitals { get; set; } = new();
    public List<HospitalVisitDashboardDepartmentRow> TodayDepartments { get; set; } = new();
    public List<HospitalVisitDashboardDoctorRow> TodayDoctors { get; set; } = new();
    public List<HospitalVisitDashboardTrendRow> SevenDayTrend { get; set; } = new();
    public int HistoryPage { get; set; } = 1;
    public int HistoryPageSize { get; set; } = 10;
    public int HistoryTotalDays { get; set; }
    public int HistoryTotalPages => Math.Max(1, (int)Math.Ceiling(HistoryTotalDays / (double)HistoryPageSize));
    public PagedResult<DateTime> HistoryPaging { get; set; } = new();
    public DateTime? HistoryFrom { get; set; }
    public DateTime? HistoryTo { get; set; }
    public int CompletionPercent => AllowedHospitals.Count == 0 ? 0 : (int)Math.Round(TodayRegisteredHospitals * 100d / AllowedHospitals.Count);
    public int DifferenceFromYesterday => TodayTotalVisits - YesterdayTotalVisits;
}

public class HospitalVisitDashboardHospitalRow
{
    public int HospitalId { get; set; }
    public string HospitalTitle { get; set; } = "";
    public bool IsRegistered { get; set; }
    public int? StatisticId { get; set; }
    public int TotalVisits { get; set; }
    public string DoctorName { get; set; } = "-";
    public string RegistrarName { get; set; } = "-";
    public DateTime? RegisteredAt { get; set; }
}

public class HospitalVisitDashboardDepartmentRow
{
    public string DepartmentTitle { get; set; } = "";
    public int TotalVisits { get; set; }
}

public class HospitalVisitDashboardDoctorRow
{
    public string DoctorName { get; set; } = "";
    public int TotalVisits { get; set; }
}

public class HospitalVisitDashboardTrendRow
{
    public DateTime Date { get; set; }
    public int TotalVisits { get; set; }
}
