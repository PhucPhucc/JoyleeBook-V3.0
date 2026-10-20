using JoyleeBook.Public.Models.Common;
using JoyleeBook.Public.Models.Rating;

namespace JoyleeBook.Public.Interfaces;

public interface IRatingService
{
    Task<ApiResponse<SeriesRatingSummaryResponse>> GetSeriesRatingSummaryAsync(Guid seriesId, CancellationToken cancellationToken = default);
    Task<ApiResponse<RatingResponse>> GetMyRatingAsync(Guid seriesId, CancellationToken cancellationToken = default);
    Task<ApiResponse<RatingResponse>> RateSeriesAsync(Guid seriesId, int score, CancellationToken cancellationToken = default);
    Task<ApiResponse<RatingResponse>> UpdateRatingAsync(Guid seriesId, int score, CancellationToken cancellationToken = default);
    Task<ApiResponse<bool>> DeleteRatingAsync(Guid seriesId, CancellationToken cancellationToken = default);
}
