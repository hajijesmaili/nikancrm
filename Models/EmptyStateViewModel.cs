namespace NikanCRM.Models;

public class EmptyStateViewModel
{
    public string Icon { get; set; } = "bi-inbox";
    public string Title { get; set; } = "داده‌ای برای نمایش وجود ندارد";
    public string? Description { get; set; }
    public string? ActionText { get; set; }
    public string? ActionUrl { get; set; }
    public string ActionCssClass { get; set; } = "btn btn-main";
    public string? ActionIcon { get; set; }
    public string CssClass { get; set; } = "nikan-empty-state";
}
