namespace JoyleeBook.Web.Models.Chapter;

public sealed record ChapterDetailResponse(
    Guid Id,
    Guid SeriesId,
    string Title,
    string Content,
    int SortOrder,
    int TotalChapters,
    DateTime CreatedAt,
    DateTime? PublishedAt,
    DateTime UpdatedAt
);
