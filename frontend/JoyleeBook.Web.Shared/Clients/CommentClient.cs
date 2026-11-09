using JoyleeBook.Web.Shared.Clients.Interfaces;
using JoyleeBook.Web.Shared.Models.Comment;
using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Http;

namespace JoyleeBook.Web.Shared.Clients;

// Gọi API bình luận qua Gateway; ApiClient tự gắn Bearer token khi đã đăng nhập
public class CommentClient : ICommentClient
{
    private readonly IApiClient _apiClient;

    public CommentClient(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    // Bình luận của cả bộ truyện (tab Thảo luận & Đánh giá)
    public async Task<ApiResponse<PagedResponse<CommentResponse>>> GetBySeriesAsync(
        Guid seriesId,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.GetAsync<PagedResponse<CommentResponse>>(
            $"/api/comments?seriesId={seriesId}&page={page}&pageSize={pageSize}",
            cancellationToken);
    }

    // Bình luận của 1 chương (cuối trang đọc)
    public async Task<ApiResponse<PagedResponse<CommentResponse>>> GetByChapterAsync(
        Guid chapterId,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.GetAsync<PagedResponse<CommentResponse>>(
            $"/api/comments?chapterId={chapterId}&page={page}&pageSize={pageSize}",
            cancellationToken);
    }

    // Viết bình luận mới
    public async Task<ApiResponse<CommentResponse>> CreateAsync(
        Guid seriesId,
        Guid chapterId,
        string content,
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.PostAsync<CommentResponse>(
            "/api/comments",
            new CreateCommentRequest(seriesId, chapterId, content),
            cancellationToken);
    }

    // Sửa bình luận
    public async Task<ApiResponse<CommentResponse>> UpdateAsync(
        Guid commentId,
        string content,
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.PutAsync<CommentResponse>(
            $"/api/comments/{commentId}",
            new UpdateCommentRequest(content),
            cancellationToken);
    }

    // Xóa bình luận
    public async Task<ApiResponse<bool>> DeleteAsync(
        Guid commentId,
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.DeleteAsync(
            $"/api/comments/{commentId}",
            cancellationToken);
    }

    // Báo cáo bình luận vi phạm
    public async Task<ApiResponse<CommentReportResponse>> ReportAsync(
        Guid commentId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.PostAsync<CommentReportResponse>(
            $"/api/comments/{commentId}/reports",
            new ReportCommentRequest(reason),
            cancellationToken);
    }
}
