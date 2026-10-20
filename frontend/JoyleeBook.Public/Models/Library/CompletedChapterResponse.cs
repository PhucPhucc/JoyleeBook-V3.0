namespace JoyleeBook.Public.Models.Library;

public sealed record CompletedChapterResponse(
    Guid ChapterId,
    Guid SeriesId,
    int ChapterSortOrder,
    DateTime CompletedAtUtc);
