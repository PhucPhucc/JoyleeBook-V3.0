using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Chapters.Api.DTOs.Requests;

public sealed record CreateChapterRequest(
    Guid SeriesId,

    [Required, StringLength(200, MinimumLength = 1)]
    string Title,

    [Required]
    string Content,

    int? SortOrder,

    DateTime? PublishedAt
);

public sealed record UpdateChapterRequest(
    [Required, StringLength(200, MinimumLength = 1)]
    string Title,

    [Required]
    string Content,

    int SortOrder,

    DateTime? PublishedAt
);

public sealed record ReorderChapterItem(
    Guid ChapterId,
    int SortOrder
);

public sealed record ReorderChaptersRequest(
    Guid SeriesId,
    List<ReorderChapterItem> Chapters
);

public sealed record RejectChapterRequest(
    [Required, StringLength(1000, MinimumLength = 1)]
    string Reason
);

// Yêu cầu nội bộ từ Export API: null/rỗng ChapterIds nghĩa là lấy mọi chương đã xuất bản của series.
public sealed record ExportContentRequest(
    Guid SeriesId,
    IReadOnlyList<Guid>? ChapterIds
);
