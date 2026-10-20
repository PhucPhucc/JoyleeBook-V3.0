namespace JoyleeBook.Web.Shared.Models.Library;

public sealed record CompletedChapterResponse(
    Guid ChapterId,
    Guid SeriesId,
    int ChapterSortOrder,
    DateTime CompletedAtUtc);
