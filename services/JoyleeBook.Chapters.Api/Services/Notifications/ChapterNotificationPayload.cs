namespace JoyleeBook.Chapters.Api.Services.Notifications;

public sealed record ChapterNotificationPayload(
    Guid UserId,
    int Type,
    string Title,
    string Message,
    string? Url = null);
