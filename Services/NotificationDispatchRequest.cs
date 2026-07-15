namespace NikanCRM.Services;

public class NotificationDispatchRequest
{
    public int? UserId { get; set; }
    public string? Mobile { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Priority { get; set; } = "عادی";
    public string? Url { get; set; }
    public bool SendInApp { get; set; } = true;
    public bool SendSms { get; set; }
    public DateTime SendAt { get; set; } = DateTime.Now;
    public string? EntityName { get; set; }
    public int? EntityId { get; set; }
    public int? CreatedByUserId { get; set; }
    public string DeduplicationKey { get; set; } = string.Empty;
    public int MaxRetryCount { get; set; } = 3;
}
