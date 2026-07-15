namespace NikanCRM.Models;

public class ReportCountItem
{
    public string Title { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal Amount { get; set; }
    public string? Url { get; set; }
}

public class ReportGroupItem
{
    public string Title { get; set; } = string.Empty;
    public int Count { get; set; }
    public string? Url { get; set; }
    public List<ReportCountItem> Children { get; set; } = new();
}

public class ReportsDashboardViewModel
{
    public int TotalPatients { get; set; }
    public int ActivePatients { get; set; }
    public int ClosedPatients { get; set; }
    public int ActiveHospitalizations { get; set; }
    public int ActiveHomeCares { get; set; }
    public int PendingFollowUps { get; set; }
    public int OverdueFollowUps { get; set; }
    public int OpenReferrals { get; set; }
    public int PendingServices { get; set; }
    public int CompletedServices { get; set; }
    public int PendingReferrerPayments { get; set; }

    public List<ReportCountItem> PatientsBySource { get; set; } = new();
    public List<ReportCountItem> HospitalizationsByHospital { get; set; } = new();
    public List<ReportCountItem> HospitalizationsByHospitalDepartment { get; set; } = new();
    public List<ReportGroupItem> HospitalizationDepartmentGroups { get; set; } = new();
    public List<DoctorHospitalizationReportItem> HospitalizationsByDoctor { get; set; } = new();
    public string? SelectedManagementHospitalName { get; set; }
    public string? SelectedManagementWardName { get; set; }
    public int SelectedManagementHospitalizationCount { get; set; }
    public List<ReportCountItem> HomeCareByStatus { get; set; } = new();
    public List<ReportCountItem> FollowUpsByStatus { get; set; } = new();
    public List<ReportCountItem> ServicesByType { get; set; } = new();
    public List<ReportCountItem> ReferralsByType { get; set; } = new();
}


public class DoctorHospitalizationReportItem
{
    public string HospitalName { get; set; } = string.Empty;
    public string WardName { get; set; } = string.Empty;
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public int PatientCount { get; set; }
    public int RecordCount { get; set; }
    public string? Url { get; set; }
}
