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
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IReadOnlyList<GenreResponse> Genres = default!);
