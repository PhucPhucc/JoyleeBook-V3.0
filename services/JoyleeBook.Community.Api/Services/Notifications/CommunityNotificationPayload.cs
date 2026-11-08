namespace JoyleeBook.Community.Api.Services.Notifications;

public sealed record CommunityNotificationPayload(
    Guid UserId,
    int Type,
    string Title,
    string Message,
    string? Url = null);
