namespace JoyleeBook.Authentication.Api.Services.Notifications.Interfaces;

public interface IAuthNotificationClient
{
    Task<bool> SendNotificationAsync(AuthNotificationPayload payload, CancellationToken cancellationToken = default);
}
