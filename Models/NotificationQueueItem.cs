using System.ComponentModel.DataAnnotations;

namespace NikanCRM.Models;

public static class NotificationQueueStatus
{
    public const string Pending = "Pending";
    public const string Processing = "Processing";
    public const string Completed = "Completed";
    public const string Failed = "Failed";
    public const string Cancelled = "Cancelled";
}

public class NotificationQueueItem
{
    public long Id { get; set; }

    public int? UserId { get; set; }
    public AppUser? User { get; set; }

    [MaxLength(30)]
    public string? MobileSnapshot { get; set; }

    [Required, MaxLength(250)]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(2000)]
    public string Message { get; set; } = string.Empty;

    [MaxLength(30)]
    public string Priority { get; set; } = "عادی";

    [MaxLength(1000)]
    public string? Url { get; set; }

    public bool SendInApp { get; set; } = true;
    public bool SendSms { get; set; }

    public DateTime SendAt { get; set; }
    public DateTime? NextAttemptAt { get; set; }

    [Required, MaxLength(30)]
    public string Status { get; set; } = NotificationQueueStatus.Pending;

    public int RetryCount { get; set; }
    public int MaxRetryCount { get; set; } = 3;

    [MaxLength(2000)]
    public string? LastError { get; set; }

    [MaxLength(100)]
    public string? EntityName { get; set; }
    public int? EntityId { get; set; }

    [Required, MaxLength(220)]
    public string DeduplicationKey { get; set; } = string.Empty;

    public int? CreatedByUserId { get; set; }
    public AppUser? CreatedByUser { get; set; }

    public int? SmsMessageLogId { get; set; }
    public SmsMessageLog? SmsMessageLog { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? ProcessingStartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? FailedAt { get; set; }
}
