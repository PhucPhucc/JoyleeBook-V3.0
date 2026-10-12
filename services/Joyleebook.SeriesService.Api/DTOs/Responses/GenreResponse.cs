namespace JoyleeBook.SeriesService.Api.DTOs.Responses;

public sealed record GenreResponse(
    Guid Id,
    string Name,
    string Description,
    DateTime CreatedAt,
    DateTime UpdatedAt);
