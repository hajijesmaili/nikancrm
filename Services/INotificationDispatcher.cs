namespace NikanCRM.Services;

public interface INotificationDispatcher
{
    Task<long> EnqueueAsync(NotificationDispatchRequest request, CancellationToken cancellationToken = default);
}
