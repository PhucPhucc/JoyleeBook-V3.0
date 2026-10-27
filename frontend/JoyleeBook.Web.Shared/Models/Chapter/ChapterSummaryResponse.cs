namespace JoyleeBook.Web.Shared.Models.Chapter;

public sealed record ChapterSummaryResponse(
    Guid Id,
    Guid SeriesId,
    Guid AuthorId,
    int SortOrder,
    string Title,
    ChapterStatus Status,
    DateTime CreatedAt,
    DateTime? PublishedAt,
    DateTime UpdatedAt,
    string? RejectionReason = null,
    Guid? ReviewedBy = null,
    DateTime? ReviewedAt = null);
