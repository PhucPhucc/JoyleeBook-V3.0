using JoyleeBook.Web.Interfaces;
using JoyleeBook.Web.Models.Common;
using JoyleeBook.Web.Models.Rating;
using JoyleeBook.Web.Services.Common;

namespace JoyleeBook.Web.Services;

public class RatingService(IApiClient apiClient) : IRatingService
{
    public async Task<ApiResponse<StoryRatingSummaryResponse>> GetStoryRatingSummaryAsync(
        Guid storyId,
        CancellationToken cancellationToken = default)
    {
        return await apiClient.GetAsync<StoryRatingSummaryResponse>(
            $"/api/ratings/story/{storyId}",
            cancellationToken);
    }

    public async Task<ApiResponse<RatingResponse>> GetMyRatingAsync(
        Guid storyId,
        CancellationToken cancellationToken = default)
    {
        return await apiClient.GetAuthorizedAsync<RatingResponse>(
            $"/api/ratings/story/{storyId}/my-rating",
            cancellationToken);
    }

    public async Task<ApiResponse<RatingResponse>> RateStoryAsync(
        Guid storyId,
        int score,
        CancellationToken cancellationToken = default)
    {
        return await apiClient.PostAsync<RatingResponse>(
            "/api/ratings",
            new RateStoryRequest(storyId, score),
            cancellationToken);
    }

    public async Task<ApiResponse<RatingResponse>> UpdateRatingAsync(
        Guid storyId,
        int score,
        CancellationToken cancellationToken = default)
    {
        return await apiClient.PutAsync<RatingResponse>(
            $"/api/ratings/story/{storyId}",
            new UpdateRatingRequest(score),
            cancellationToken);
    }

    public async Task<ApiResponse<bool>> DeleteRatingAsync(
        Guid storyId,
        CancellationToken cancellationToken = default)
    {
        return await apiClient.DeleteAsync(
            $"/api/ratings/story/{storyId}",
            cancellationToken);
    }
}
