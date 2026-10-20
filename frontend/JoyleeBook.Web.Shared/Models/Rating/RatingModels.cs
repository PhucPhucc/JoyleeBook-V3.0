namespace JoyleeBook.Web.Shared.Models.Rating;

public sealed record RateSeriesRequest(Guid SeriesId, int Score);

public sealed record UpdateRatingRequest(int Score);

public sealed record RatingResponse(
    Guid Id,
    Guid SeriesId,
    Guid UserId,
    int Score,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed record SeriesRatingSummaryResponse(
    Guid SeriesId,
    double AverageRating,
    int TotalRatings,
    Dictionary<int, int> Distribution);
