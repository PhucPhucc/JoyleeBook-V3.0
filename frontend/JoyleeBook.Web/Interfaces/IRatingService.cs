using JoyleeBook.Web.Models.Common;
using JoyleeBook.Web.Models.Rating;

namespace JoyleeBook.Web.Interfaces;

public interface IRatingService
{
    Task<ApiResponse<StoryRatingSummaryResponse>> GetStoryRatingSummaryAsync(Guid storyId, CancellationToken cancellationToken = default);
    Task<ApiResponse<RatingResponse>> GetMyRatingAsync(Guid storyId, CancellationToken cancellationToken = default);
    Task<ApiResponse<RatingResponse>> RateStoryAsync(Guid storyId, int score, CancellationToken cancellationToken = default);
    Task<ApiResponse<RatingResponse>> UpdateRatingAsync(Guid storyId, int score, CancellationToken cancellationToken = default);
    Task<ApiResponse<bool>> DeleteRatingAsync(Guid storyId, CancellationToken cancellationToken = default);
}
