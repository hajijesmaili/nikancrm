namespace NikanCRM.Models;

public class HospitalizationReportViewModel
{
    public string? HospitalName { get; set; }
    public string? WardName { get; set; }
    public string? Status { get; set; }
    public int? DoctorId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }

    public List<PatientHospitalization> Items { get; set; } = new();
    public List<HospitalizationGroupCount> ByHospital { get; set; } = new();
    public List<HospitalizationDepartmentCount> ByHospitalDepartment { get; set; } = new();
    public List<HospitalizationDoctorCount> ByDoctor { get; set; } = new();

    public int TotalPatients => Items.Select(x => x.PatientId).Distinct().Count();
    public int TotalRecords => Items.Count;
}

public class HospitalizationGroupCount
{
    public string Title { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class HospitalizationDepartmentCount
{
    public string HospitalName { get; set; } = string.Empty;
    public string WardName { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class HospitalizationDoctorCount
{
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public int Count { get; set; }
}
