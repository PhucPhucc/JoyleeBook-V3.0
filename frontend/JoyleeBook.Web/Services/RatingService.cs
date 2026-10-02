using JoyleeBook.Web.Interfaces;
using JoyleeBook.Web.Models.Common;
using JoyleeBook.Web.Models.Rating;
using JoyleeBook.Web.Services.Common;

namespace JoyleeBook.Web.Services;

// Gọi API đánh giá qua Gateway; ApiClient tự gắn Bearer token khi đã đăng nhập
public class RatingService(IApiClient apiClient) : IRatingService
{
    // Thống kê đánh giá (không cần đăng nhập)
    public async Task<ApiResponse<StoryRatingSummaryResponse>> GetStoryRatingSummaryAsync(
        Guid storyId,
        CancellationToken cancellationToken = default)
    {
        return await apiClient.GetAsync<StoryRatingSummaryResponse>(
            $"/api/ratings/story/{storyId}",
            cancellationToken);
    }

    // Đánh giá của mình: GetAuthorizedAsync trả 401 ngay nếu chưa đăng nhập
    public async Task<ApiResponse<RatingResponse>> GetMyRatingAsync(
        Guid storyId,
        CancellationToken cancellationToken = default)
    {
        return await apiClient.GetAuthorizedAsync<RatingResponse>(
            $"/api/ratings/story/{storyId}/my-rating",
            cancellationToken);
    }

    // Gửi đánh giá (backend tự tạo mới hoặc cập nhật)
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

    // Sửa điểm đánh giá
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

    // Xóa đánh giá của mình
    public async Task<ApiResponse<bool>> DeleteRatingAsync(
        Guid storyId,
        CancellationToken cancellationToken = default)
    {
        return await apiClient.DeleteAsync(
            $"/api/ratings/story/{storyId}",
            cancellationToken);
    }
}
