namespace JoyleeBook.Chapters.Api.Services.Community.Interfaces;

public interface IReportCleanupClient
{
    Task<bool> DeletePendingForChapterAsync(Guid chapterId, CancellationToken cancellationToken);
}
