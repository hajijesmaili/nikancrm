using System.ComponentModel.DataAnnotations;

namespace NikanCRM.Models;

public class Meeting
{
    public int Id { get; set; }
    [Required, MaxLength(250)] public string Title { get; set; } = string.Empty;
    public DateTime StartAt { get; set; }
    public DateTime? EndAt { get; set; }
    [MaxLength(50)] public string MeetingType { get; set; } = "حضوری";
    [MaxLength(50)] public string Priority { get; set; } = "عادی";
    [MaxLength(300)] public string? Location { get; set; }
    [MaxLength(500)] public string? OnlineLink { get; set; }
    [MaxLength(2000)] public string? Description { get; set; }
    public int CreatedByUserId { get; set; }
    public AppUser? CreatedByUser { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public int? UpdatedByUserId { get; set; }
    public AppUser? UpdatedByUser { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool IsCancelled { get; set; }
    public DateTime? CancelledAt { get; set; }
    public int? CancelledByUserId { get; set; }
    public AppUser? CancelledByUser { get; set; }
    [MaxLength(500)] public string? CancellationReason { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public int? DeletedByUserId { get; set; }
    public AppUser? DeletedByUser { get; set; }
    public List<MeetingParticipant> Participants { get; set; } = new();
    public List<MeetingReminder> Reminders { get; set; } = new();
}

public class MeetingParticipant
{
    public int Id { get; set; }
    public int MeetingId { get; set; }
    public Meeting? Meeting { get; set; }
    public int UserId { get; set; }
    public AppUser? User { get; set; }
    [MaxLength(30)] public string ResponseStatus { get; set; } = "دعوت‌شده";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public class MeetingReminder
{
    public int Id { get; set; }
    public int MeetingId { get; set; }
    public Meeting? Meeting { get; set; }
    public int MinutesBefore { get; set; }
    public DateTime DueAt { get; set; }
    public bool InAppEnabled { get; set; } = true;
    public bool SmsEnabled { get; set; }
    public bool IsCancelled { get; set; }
    public bool IsProcessed { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public List<MeetingReminderDelivery> Deliveries { get; set; } = new();
}

public class MeetingReminderDelivery
{
    public int Id { get; set; }
    public int MeetingReminderId { get; set; }
    public MeetingReminder? Reminder { get; set; }
    public int UserId { get; set; }
    public AppUser? User { get; set; }
    [MaxLength(30)] public string? MobileSnapshot { get; set; }
    public DateTime? InAppSentAt { get; set; }
    public DateTime? SmsSentAt { get; set; }
    [MaxLength(50)] public string SmsStatus { get; set; } = "در انتظار";
    [MaxLength(1000)] public string? SmsError { get; set; }
    public int? SmsMessageLogId { get; set; }
    public SmsMessageLog? SmsMessageLog { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
