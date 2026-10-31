namespace JoyleeBook.Community.Api.Services.Notifications.Interfaces;

public interface ICommunityNotificationClient
{
    Task<bool> SendNotificationAsync(CommunityNotificationPayload payload, CancellationToken cancellationToken = default);
}
