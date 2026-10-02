using JoyleeBook.Web.Interfaces;
using JoyleeBook.Web.Models.Comment;
using JoyleeBook.Web.Models.Common;
using JoyleeBook.Web.Services.Common;

namespace JoyleeBook.Web.Services;

public class CommentService(IApiClient apiClient) : ICommentService
{
    public async Task<ApiResponse<PagedResponse<CommentResponse>>> GetBySeriesAsync(
        Guid seriesId,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        return await apiClient.GetAsync<PagedResponse<CommentResponse>>(
            $"/api/comments?seriesId={seriesId}&page={page}&pageSize={pageSize}",
            cancellationToken);
    }

    public async Task<ApiResponse<PagedResponse<CommentResponse>>> GetByChapterAsync(
        Guid chapterId,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        return await apiClient.GetAsync<PagedResponse<CommentResponse>>(
            $"/api/comments?chapterId={chapterId}&page={page}&pageSize={pageSize}",
            cancellationToken);
    }

    public async Task<ApiResponse<CommentResponse>> CreateAsync(
        Guid seriesId,
        Guid chapterId,
        string content,
        CancellationToken cancellationToken = default)
    {
        return await apiClient.PostAsync<CommentResponse>(
            "/api/comments",
            new CreateCommentRequest(seriesId, chapterId, content),
            cancellationToken);
    }

    public async Task<ApiResponse<CommentResponse>> UpdateAsync(
        Guid commentId,
        string content,
        CancellationToken cancellationToken = default)
    {
        return await apiClient.PutAsync<CommentResponse>(
            $"/api/comments/{commentId}",
            new UpdateCommentRequest(content),
            cancellationToken);
    }

    public async Task<ApiResponse<bool>> DeleteAsync(
        Guid commentId,
        CancellationToken cancellationToken = default)
    {
        return await apiClient.DeleteAsync(
            $"/api/comments/{commentId}",
            cancellationToken);
    }

    public async Task<ApiResponse<CommentReportResponse>> ReportAsync(
        Guid commentId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        return await apiClient.PostAsync<CommentReportResponse>(
            $"/api/comments/{commentId}/reports",
            new ReportCommentRequest(reason),
            cancellationToken);
    }
}
