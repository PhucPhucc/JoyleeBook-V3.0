namespace JoyleeBook.Web.Shared.Models.Chapter;

public sealed record ChapterDetailResponse(
    Guid Id,
    Guid SeriesId,
    Guid AuthorId,
    int SortOrder,
    string Title,
    string? Content,
    ChapterStatus Status,
    DateTime CreatedAt,
    DateTime? PublishedAt,
    DateTime UpdatedAt,
    int TotalChapters = 0,
    string? RejectionReason = null,
    Guid? ReviewedBy = null,
    DateTime? ReviewedAt = null);
