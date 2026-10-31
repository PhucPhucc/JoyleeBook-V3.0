using JoyleeBook.Chapters.Api.Entities;

namespace JoyleeBook.Chapters.Api.DTOs.Response;

public sealed record PagedResponse<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages
);

public sealed record ChapterSummaryResponse(
    Guid Id, Guid SeriesId, Guid AuthorId, int SortOrder, string Title,
    ChapterStatus Status,
    DateTime CreatedAt, DateTime? PublishedAt, DateTime UpdatedAt,
    string? RejectionReason = null,
    Guid? ReviewedBy = null,
    DateTime? ReviewedAt = null
);

// TotalChapters gồm chapter đã xuất bản và chapter của chính người gọi; người gọi ẩn danh có Total = Published.
public sealed record SeriesChapterStatsResponse(Guid SeriesId, int PublishedChapters, int TotalChapters);

public sealed record ChapterDetailResponse(
    Guid Id, Guid SeriesId, Guid AuthorId, string Title, string Content, int SortOrder, int TotalChapters,
    ChapterStatus Status,
    DateTime CreatedAt, DateTime? PublishedAt, DateTime UpdatedAt,
    string? RejectionReason = null,
    Guid? ReviewedBy = null,
    DateTime? ReviewedAt = null
);

public sealed record ChapterExportItem(Guid Id, int SortOrder, string Title, string Content, DateTime? PublishedAt);

// Truncated = true khi series có nhiều chương đã xuất bản hơn giới hạn và danh sách đã bị cắt.
public sealed record ExportContentResponse(
    Guid SeriesId,
    IReadOnlyList<ChapterExportItem> Chapters,
    int TotalPublished,
    bool Truncated
);
