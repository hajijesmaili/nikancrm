namespace NikanCRM.Models;

public class MyWorkViewModel
{
    public List<PatientReferral> WaitingReferrals { get; set; } = new();
    public List<PatientServiceRecord> AvailableServices { get; set; } = new();
    public List<PatientServiceRecord> DoneServices { get; set; } = new();
    public string? ServiceScope { get; set; }
}
