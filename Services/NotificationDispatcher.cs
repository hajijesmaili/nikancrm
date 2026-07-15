using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Models;

namespace NikanCRM.Services;

public class NotificationDispatcher : INotificationDispatcher
{
    private readonly AppDbContext _db;

    public NotificationDispatcher(AppDbContext db)
    {
        _db = db;
    }

    public async Task<long> EnqueueAsync(NotificationDispatchRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.DeduplicationKey))
            throw new ArgumentException("DeduplicationKey is required.", nameof(request));

        var existingId = await _db.NotificationQueueItems
            .Where(x => x.DeduplicationKey == request.DeduplicationKey)
            .Select(x => (long?)x.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (existingId.HasValue)
            return existingId.Value;

        var item = new NotificationQueueItem
        {
            UserId = request.UserId,
            MobileSnapshot = string.IsNullOrWhiteSpace(request.Mobile) ? null : request.Mobile.Trim(),
            Title = request.Title.Trim(),
            Message = request.Message.Trim(),
            Priority = request.Priority,
            Url = request.Url,
            SendInApp = request.SendInApp,
            SendSms = request.SendSms,
            SendAt = request.SendAt,
            NextAttemptAt = request.SendAt,
            EntityName = request.EntityName,
            EntityId = request.EntityId,
            CreatedByUserId = request.CreatedByUserId,
            DeduplicationKey = request.DeduplicationKey.Trim(),
            MaxRetryCount = Math.Clamp(request.MaxRetryCount, 1, 10),
            Status = NotificationQueueStatus.Pending,
            CreatedAt = DateTime.Now
        };

        _db.NotificationQueueItems.Add(item);
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            return item.Id;
        }
        catch (DbUpdateException)
        {
            _db.Entry(item).State = EntityState.Detached;
            return await _db.NotificationQueueItems
                .Where(x => x.DeduplicationKey == request.DeduplicationKey)
                .Select(x => x.Id)
                .SingleAsync(cancellationToken);
        }
    }
}
