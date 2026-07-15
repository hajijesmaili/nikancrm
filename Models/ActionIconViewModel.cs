namespace NikanCRM.Models;

public class ActionIconViewModel
{
    public string Href { get; set; } = "#";
    public string Icon { get; set; } = "bi-circle";
    public string Title { get; set; } = string.Empty;
    public string CssClass { get; set; } = "patient-action-icon primary";
    public bool OpenInNewTab { get; set; }
    public string? AriaLabel { get; set; }
    public string? DataTooltip { get; set; }
}

