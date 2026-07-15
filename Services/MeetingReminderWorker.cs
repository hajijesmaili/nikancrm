using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Helpers;
using NikanCRM.Models;

namespace NikanCRM.Services;

public class MeetingReminderWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<MeetingReminderWorker> _logger;
    private readonly ISystemClock _clock;

    public MeetingReminderWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<MeetingReminderWorker> logger,
        ISystemClock clock)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _clock = clock;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(20), stoppingToken);
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));

        do
        {
            await ScheduleDueRemindersAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task ScheduleDueRemindersAsync(CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var dispatcher = scope.ServiceProvider.GetRequiredService<INotificationDispatcher>();
            // Meeting and reminder timestamps are stored as Tehran-local, unspecified DateTime values.
            // Always compare them against the same Tehran-local clock, never the container clock.
            var now = _clock.TehranNow.DateTime;

            var reminders = await db.MeetingReminders
                .Include(x => x.Meeting)!.ThenInclude(x => x.Participants).ThenInclude(x => x.User)
                .Include(x => x.Deliveries)
                .Where(x => !x.IsCancelled
                            && !x.IsProcessed
                            && x.DueAt <= now
                            && x.Meeting != null
                            && !x.Meeting.IsDeleted
                            && !x.Meeting.IsCancelled
                            && x.Meeting.StartAt > now)
                .OrderBy(x => x.DueAt)
                .Take(50)
                .ToListAsync(ct);

            foreach (var reminder in reminders)
            {
                var meeting = reminder.Meeting!;
                foreach (var participant in meeting.Participants.Where(x => x.User != null && x.User.IsActive))
                {
                    var delivery = reminder.Deliveries.FirstOrDefault(x => x.UserId == participant.UserId);
                    if (delivery == null)
                    {
                        delivery = new MeetingReminderDelivery
                        {
                            MeetingReminderId = reminder.Id,
                            UserId = participant.UserId,
                            MobileSnapshot = participant.User!.Mobile,
                            CreatedAt = now
                        };
                        db.MeetingReminderDeliveries.Add(delivery);
                        reminder.Deliveries.Add(delivery);
                        await db.SaveChangesAsync(ct);
                    }

                    var remaining = reminder.MinutesBefore >= 1440
                        ? "فردا"
                        : reminder.MinutesBefore >= 60
                            ? "تا یک ساعت دیگر"
                            : "به‌زودی";

                    var inAppMessage = $"جلسه «{meeting.Title}» {remaining}، ساعت {meeting.StartAt.ToPersianTime()} برگزار می‌شود.";
                    var smsMessage = $"یادآوری جلسه\n{inAppMessage}\nنیکان سلامت";

                    await dispatcher.EnqueueAsync(new NotificationDispatchRequest
                    {
                        UserId = participant.UserId,
                        Mobile = participant.User!.Mobile,
                        Title = "یادآوری جلسه",
                        Message = reminder.SmsEnabled ? smsMessage : inAppMessage,
                        Priority = meeting.Priority == "فوری" ? "فوری" : "مهم",
                        Url = $"/Meetings/Details/{meeting.Id}",
                        SendInApp = reminder.InAppEnabled,
                        SendSms = reminder.SmsEnabled,
                        SendAt = now,
                        EntityName = "MeetingReminderDelivery",
                        EntityId = delivery.Id,
                        CreatedByUserId = meeting.CreatedByUserId,
                        DeduplicationKey = $"meeting-reminder:{reminder.Id}:user:{participant.UserId}",
                        MaxRetryCount = 3
                    }, ct);
                }

                reminder.IsProcessed = true;
                reminder.ProcessedAt = now;
                await db.SaveChangesAsync(ct);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Meeting reminder scheduling failed.");
        }
    }
}
