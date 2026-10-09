namespace JoyleeBook.Library.Api.DTOs.Response;

public sealed record ReadingProgressResponse(
        Guid Id,
        Guid UserId,
        Guid SeriesId,
        Guid ChapterId,
        int ChapterSortOrder,
        float ScrollPercentage,
        bool IsCompleted,
    DateTime LastReadAtUtc
);

public sealed record CompletedChapterResponse(
    Guid ChapterId,
    Guid SeriesId,
    int ChapterSortOrder,
    DateTime CompletedAtUtc
);
