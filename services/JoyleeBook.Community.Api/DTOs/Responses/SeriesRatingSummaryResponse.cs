namespace JoyleeBook.Community.Api.DTOs.Responses;

public sealed record SeriesRatingSummaryResponse(
    Guid SeriesId,
    double AverageRating,
    int TotalRatings,
    Dictionary<int, int> Distribution);
