namespace JoyleeBook.Web.Shared.Models.Library;

public sealed record ReadingProgressResponse(
    Guid Id,
    Guid UserId,
    Guid SeriesId,
    Guid ChapterId,
    int ChapterSortOrder,
    float ScrollPercentage,
    bool IsCompleted,
    DateTime LastReadAtUtc);
