using JoyleeBook.SeriesService.Api.Common;

namespace JoyleeBook.SeriesService.Api.Services.Interfaces;

public interface ISeriesRatingClient
{
    Task<Result<IReadOnlyDictionary<Guid, SeriesRatingBrief>>> GetRatingBriefsAsync(
        IReadOnlyCollection<Guid> seriesIds,
        CancellationToken cancellationToken);
}

public sealed record SeriesRatingBrief(double AverageRating, int TotalRatings);
