namespace JoyleeBook.Community.Api.DTOs.Responses;

public sealed record RatingResponse(
    Guid Id,
    Guid StoryId,
    Guid UserId,
    int Score,
    DateTime CreatedAt,
    DateTime UpdatedAt);
