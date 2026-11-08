using Joyleebook.SeriesService.Api.Entities;

namespace JoyleeBook.SeriesService.Api.DTOs.Responses;

public sealed record SeriesResponse(
    Guid Id,
    Guid AuthorId,
    string Title,
    string Description,
    string CoverImageUrl,
    StatusEnum Status,
    bool IsPublish,
    bool IsDeleted,
    bool IsLocked,
    string? LockedReason,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IReadOnlyList<GenreResponse> Genres = default!,
    SeriesMetricsResponse? Metrics = null);

// Chỉ có ở endpoint dành cho tác giả; từng trường null khi service nguồn (Chapters/Community) không phản hồi.
public sealed record SeriesMetricsResponse(
    int? ChapterCount,
    int? PublishedChapterCount,
    double? AverageRating,
    int? RatingCount);
