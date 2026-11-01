using JoyleeBook.Web.Shared.Models.Notification;

namespace JoyleeBook.Web.Shared.Notifications;

public interface INotificationRealtimeMonitor
{
    event Action<NotificationResponse>? NotificationReceived;
    Task SyncAsync(CancellationToken cancellationToken = default);
}
