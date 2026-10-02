namespace JoyleeBook.Web.Models.Chapter;

public sealed record ChapterDetailResponse(
    Guid Id,
    Guid SeriesId,
    Guid AuthorId,
    int SortOrder,
    string Title,
    string? Content,
    DateTime CreatedAt,
    DateTime? PublishedAt,
    DateTime UpdatedAt,
    int TotalChapters = 0);
