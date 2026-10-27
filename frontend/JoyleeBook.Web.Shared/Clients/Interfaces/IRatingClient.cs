using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Rating;

namespace JoyleeBook.Web.Shared.Clients.Interfaces;

public interface IRatingClient
{
    Task<ApiResponse<SeriesRatingSummaryResponse>> GetSeriesRatingSummaryAsync(Guid seriesId, CancellationToken cancellationToken = default);
    Task<ApiResponse<IReadOnlyList<SeriesRatingBriefResponse>>> GetSeriesRatingBriefsAsync(IReadOnlyCollection<Guid> seriesIds, CancellationToken cancellationToken = default);
    Task<ApiResponse<RatingResponse>> GetMyRatingAsync(Guid seriesId, CancellationToken cancellationToken = default);
    Task<ApiResponse<RatingResponse>> RateSeriesAsync(Guid seriesId, int score, CancellationToken cancellationToken = default);
    Task<ApiResponse<RatingResponse>> UpdateRatingAsync(Guid seriesId, int score, CancellationToken cancellationToken = default);
    Task<ApiResponse<bool>> DeleteRatingAsync(Guid seriesId, CancellationToken cancellationToken = default);
}
