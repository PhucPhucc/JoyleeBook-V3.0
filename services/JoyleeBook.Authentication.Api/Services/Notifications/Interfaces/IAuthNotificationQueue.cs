namespace JoyleeBook.Authentication.Api.Services.Notifications.Interfaces;

public interface IAuthNotificationQueue
{
    bool TryEnqueue(AuthNotificationPayload payload);
}
