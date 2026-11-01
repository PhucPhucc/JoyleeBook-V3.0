namespace JoyleeBook.Chapters.Api.Services.Notifications.Interfaces;

public interface IChapterNotificationClient
{
    Task<bool> SendNotificationAsync(ChapterNotificationPayload payload, CancellationToken cancellationToken = default);
}
