namespace JoyleeBook.Authentication.Api.Services.Notifications;

public sealed record AuthNotificationPayload(
    Guid UserId,
    int Type,
    string Title,
    string Message,
    string? Url = null);
