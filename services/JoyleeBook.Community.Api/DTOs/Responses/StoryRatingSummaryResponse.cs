namespace JoyleeBook.Community.Api.DTOs.Responses;

public sealed record StoryRatingSummaryResponse(
    Guid StoryId,
    double AverageRating,
    int TotalRatings,
    Dictionary<int, int> Distribution);
