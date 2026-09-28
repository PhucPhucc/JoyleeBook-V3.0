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
    DateTime CreatedAt, DateTime? PublishedAt, DateTime UpdatedAt);
