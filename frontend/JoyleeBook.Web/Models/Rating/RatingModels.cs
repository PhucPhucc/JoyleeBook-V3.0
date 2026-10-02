namespace JoyleeBook.Web.Models.Rating;

public sealed record RateStoryRequest(Guid StoryId, int Score);

public sealed record UpdateRatingRequest(int Score);

public sealed record RatingResponse(
    Guid Id,
    Guid StoryId,
    Guid UserId,
    int Score,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed record StoryRatingSummaryResponse(
    Guid StoryId,
    double AverageRating,
    int TotalRatings,
    Dictionary<int, int> Distribution);
