namespace NikanCRM.Models;

public class PageHeaderViewModel
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Subtitle { get; set; }
    public string? Icon { get; set; }
    public string? ActionText { get; set; }
    public string? ActionName { get; set; }
    public string? ControllerName { get; set; }
    public string? ActionUrl { get; set; }
    public string ActionCssClass { get; set; } = "btn btn-main";
    public string? ActionIcon { get; set; }
    public string CssClass { get; set; } = "page-header nikan-page-header";
    public string? BackAction { get; set; }
    public string? BackController { get; set; }
    public string? BackUrl { get; set; }
    public string BackText { get; set; } = "بازگشت";
    public List<PageHeaderActionViewModel> Actions { get; set; } = new();
}

public class PageHeaderActionViewModel
{
    public string Text { get; set; } = string.Empty;
    public string? Icon { get; set; }
    public string CssClass { get; set; } = "btn btn-main";
    public string? Url { get; set; }
    public string? ActionName { get; set; }
    public string? ControllerName { get; set; }
}
