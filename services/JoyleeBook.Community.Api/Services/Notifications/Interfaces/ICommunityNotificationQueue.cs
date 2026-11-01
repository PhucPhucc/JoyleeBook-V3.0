namespace JoyleeBook.Community.Api.Services.Notifications.Interfaces;

public interface ICommunityNotificationQueue
{
    bool TryEnqueue(CommunityNotificationPayload payload);
}
