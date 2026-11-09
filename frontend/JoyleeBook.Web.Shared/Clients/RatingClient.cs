using JoyleeBook.Web.Shared.Clients.Interfaces;
using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Rating;
using JoyleeBook.Web.Shared.Http;

namespace JoyleeBook.Web.Shared.Clients;

// Gọi API đánh giá qua Gateway; ApiClient tự gắn Bearer token khi đã đăng nhập
public class RatingClient : IRatingClient
{
    private readonly IApiClient _apiClient;

    public RatingClient(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    // Thống kê đánh giá (không cần đăng nhập)
    public async Task<ApiResponse<SeriesRatingSummaryResponse>> GetSeriesRatingSummaryAsync(
        Guid seriesId,
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.GetAsync<SeriesRatingSummaryResponse>(
            $"/api/ratings/series/{seriesId}",
            cancellationToken);
    }

    // Thống kê rút gọn nhiều truyện (không cần đăng nhập), tối đa 100 Id mỗi lần
    public async Task<ApiResponse<IReadOnlyList<SeriesRatingBriefResponse>>> GetSeriesRatingBriefsAsync(
        IReadOnlyCollection<Guid> seriesIds,
        CancellationToken cancellationToken = default)
    {
        var query = string.Join("&", seriesIds.Select(id => $"ids={id}"));
        return await _apiClient.GetAsync<IReadOnlyList<SeriesRatingBriefResponse>>(
            $"/api/ratings/series?{query}",
            cancellationToken);
    }

    // Đánh giá của mình: GetAuthorizedAsync trả 401 ngay nếu chưa đăng nhập
    public async Task<ApiResponse<RatingResponse>> GetMyRatingAsync(
        Guid seriesId,
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.GetAuthorizedAsync<RatingResponse>(
            $"/api/ratings/series/{seriesId}/my-rating",
            cancellationToken);
    }

    // Gửi đánh giá (backend tự tạo mới hoặc cập nhật)
    public async Task<ApiResponse<RatingResponse>> RateSeriesAsync(
        Guid seriesId,
        int score,
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.PostAsync<RatingResponse>(
            "/api/ratings",
            new RateSeriesRequest(seriesId, score),
            cancellationToken);
    }

    // Sửa điểm đánh giá
    public async Task<ApiResponse<RatingResponse>> UpdateRatingAsync(
        Guid seriesId,
        int score,
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.PutAsync<RatingResponse>(
            $"/api/ratings/series/{seriesId}",
            new UpdateRatingRequest(score),
            cancellationToken);
    }

    // Xóa đánh giá của mình
    public async Task<ApiResponse<bool>> DeleteRatingAsync(
        Guid seriesId,
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.DeleteAsync(
            $"/api/ratings/series/{seriesId}",
            cancellationToken);
    }
}
