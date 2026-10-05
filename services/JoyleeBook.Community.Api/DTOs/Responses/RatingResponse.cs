namespace JoyleeBook.Community.Api.DTOs.Responses;

public sealed record RatingResponse(
    Guid Id,
    Guid SeriesId,
    Guid UserId,
    int Score,
    DateTime CreatedAt,
    DateTime UpdatedAt);
