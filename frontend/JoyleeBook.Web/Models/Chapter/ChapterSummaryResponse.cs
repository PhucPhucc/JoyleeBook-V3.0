namespace JoyleeBook.Web.Models.Chapter;

public sealed record ChapterSummaryResponse(
    Guid Id,
    Guid SeriesId,
    Guid AuthorId,
    int SortOrder,
    string Title,
    DateTime CreatedAt,
    DateTime? PublishedAt,
    DateTime UpdatedAt);
