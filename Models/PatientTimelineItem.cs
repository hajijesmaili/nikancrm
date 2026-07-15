namespace NikanCRM.Models;

public class PatientTimelineItem
{
    public DateTime EventDate { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Subtitle { get; set; }
    public string? Status { get; set; }
    public string Icon { get; set; } = "bi-circle";
    public string Theme { get; set; } = "default";
    public string? Url { get; set; }
}
