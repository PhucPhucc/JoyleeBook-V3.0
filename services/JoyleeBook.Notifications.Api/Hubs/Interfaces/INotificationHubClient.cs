using JoyleeBook.Notifications.Api.DTOs.Responses;

namespace JoyleeBook.Notifications.Api.Hubs.Interfaces;

public interface INotificationHubClient
{
    Task ReceiveNotification(NotificationResponse notification);
}
