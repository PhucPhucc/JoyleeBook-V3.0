using JoyleeBook.Community.Api.Common;
using JoyleeBook.Community.Api.DTOs.Requests;
using JoyleeBook.Community.Api.DTOs.Responses;

namespace JoyleeBook.Community.Api.Services.Interfaces;

public interface IRatingService
{
    Task<Result<RatingResponse>> RateSeriesAsync(RateSeriesRequest request, Guid userId, CancellationToken cancellationToken = default);
    Task<Result<RatingResponse>> UpdateRatingAsync(Guid seriesId, UpdateRatingRequest request, Guid userId, CancellationToken cancellationToken = default);
    Task<Result<RatingResponse>> GetUserRatingAsync(Guid seriesId, Guid userId, CancellationToken cancellationToken = default);
    Task<Result<SeriesRatingSummaryResponse>> GetSeriesRatingSummaryAsync(Guid seriesId, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<SeriesRatingBriefResponse>>> GetSeriesRatingBriefsAsync(IReadOnlyCollection<Guid> seriesIds, CancellationToken cancellationToken = default);
    Task<Result> DeleteRatingAsync(Guid seriesId, Guid userId, CancellationToken cancellationToken = default);
}
