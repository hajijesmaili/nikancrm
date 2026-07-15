using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Models;

namespace NikanCRM.Services;

public class NotificationQueueWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<NotificationQueueWorker> _logger;
    private readonly ISystemClock _clock;

    public NotificationQueueWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<NotificationQueueWorker> logger,
        ISystemClock clock)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _clock = clock;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(25), stoppingToken);
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));

        do
        {
            await ProcessBatchAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task ProcessBatchAsync(CancellationToken ct)
    {
        try
        {
            for (var i = 0; i < 50 && !ct.IsCancellationRequested; i++)
            {
                var processed = await ProcessOneAsync(ct);
                if (!processed) break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Notification queue worker failed.");
        }
    }

    private async Task<bool> ProcessOneAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var sms = scope.ServiceProvider.GetRequiredService<ISmsService>();
        var now = _clock.TehranNow.DateTime;

        var item = await db.NotificationQueueItems
            .Where(x => x.Status == NotificationQueueStatus.Pending
                        && x.SendAt <= now
                        && (x.NextAttemptAt == null || x.NextAttemptAt <= now))
            .OrderBy(x => x.Priority == "فوری" ? 0 : x.Priority == "مهم" ? 1 : 2)
            .ThenBy(x => x.SendAt)
            .FirstOrDefaultAsync(ct);

        if (item == null) return false;

        item.Status = NotificationQueueStatus.Processing;
        item.ProcessingStartedAt = now;
        item.RetryCount++;
        await db.SaveChangesAsync(ct);

        try
        {
            if (item.SendInApp && item.UserId.HasValue)
            {
                var alreadyCreated = await db.InternalNotifications.AnyAsync(x =>
                    x.AssignedToUserId == item.UserId && x.Url == item.Url && x.Title == item.Title && x.Message == item.Message, ct);

                if (!alreadyCreated)
                {
                    db.InternalNotifications.Add(new InternalNotification
                    {
                        Title = item.Title,
                        Message = item.Message,
                        AssignedToUserId = item.UserId,
                        Priority = item.Priority,
                        Url = item.Url,
                        CreatedAt = now
                    });
                    await db.SaveChangesAsync(ct);
                }
            }

            if (item.SendSms)
            {
                var result = await sms.SendAsync(new SmsSendRequest
                {
                    RecipientMobile = item.MobileSnapshot ?? string.Empty,
                    MessageText = item.Message,
                    MessageType = item.Title,
                    EntityName = item.EntityName,
                    EntityId = item.EntityId,
                    CreatedByUserId = item.CreatedByUserId
                }, ct);

                item.SmsMessageLogId = result.LogId;
                if (!result.Succeeded)
                    throw new InvalidOperationException(result.ErrorMessage ?? result.Status ?? "SMS send failed.");
            }

            item.Status = NotificationQueueStatus.Completed;
            item.CompletedAt = now;
            item.LastError = null;
            await UpdateMeetingDeliveryAsync(db, item, true, null, ct);
            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            item.LastError = ex.Message;
            if (item.RetryCount >= item.MaxRetryCount)
            {
                item.Status = NotificationQueueStatus.Failed;
                item.FailedAt = now;
                await UpdateMeetingDeliveryAsync(db, item, false, ex.Message, ct);
            }
            else
            {
                item.Status = NotificationQueueStatus.Pending;
                item.ProcessingStartedAt = null;
                item.NextAttemptAt = now.Add(GetRetryDelay(item.RetryCount));
            }
            await db.SaveChangesAsync(ct);
        }

        return true;
    }

    private static TimeSpan GetRetryDelay(int retryCount) => retryCount switch
    {
        <= 1 => TimeSpan.FromMinutes(5),
        2 => TimeSpan.FromMinutes(15),
        _ => TimeSpan.FromHours(1)
    };

    private async Task UpdateMeetingDeliveryAsync(AppDbContext db, NotificationQueueItem item, bool succeeded, string? error, CancellationToken ct)
    {
        if (!string.Equals(item.EntityName, "MeetingReminderDelivery", StringComparison.OrdinalIgnoreCase) || !item.EntityId.HasValue)
            return;

        var delivery = await db.MeetingReminderDeliveries.FirstOrDefaultAsync(x => x.Id == item.EntityId.Value, ct);
        if (delivery == null) return;

        if (item.SendInApp && succeeded)
            delivery.InAppSentAt ??= _clock.TehranNow.DateTime;

        if (item.SendSms)
        {
            delivery.SmsStatus = succeeded ? "ارسال شد" : "ارسال ناموفق";
            delivery.SmsSentAt = succeeded ? _clock.TehranNow.DateTime : null;
            delivery.SmsError = error;
            delivery.SmsMessageLogId = item.SmsMessageLogId;
        }
    }
}
