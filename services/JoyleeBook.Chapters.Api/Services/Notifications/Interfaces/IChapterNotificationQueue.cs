namespace JoyleeBook.Chapters.Api.Services.Notifications.Interfaces;

public interface IChapterNotificationQueue
{
    bool TryEnqueue(ChapterNotificationPayload payload);
}
