namespace JoyleeBook.Library.Api.DTOs.Request;

public sealed record UpsertReadingProgressRequest(
    Guid SeriesId,
    Guid ChapterId,
    int ChapterSortOrder = 0,
    float ScrollPercentage = 0,
    bool IsCompleted = false,
    DateTime? ReadAtUtc = null
);

public sealed record BookmarkSeriesRequest(
    Guid SeriesId
);

