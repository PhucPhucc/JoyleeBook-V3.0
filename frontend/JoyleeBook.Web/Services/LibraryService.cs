using JoyleeBook.Web.Interfaces;
using JoyleeBook.Web.Models.Common;
using JoyleeBook.Web.Models.Library;
using JoyleeBook.Web.Services.Common;

namespace JoyleeBook.Web.Services;

public sealed class LibraryService(IApiClient apiClient) : ILibraryService
{
    public Task<ApiResponse<ReadingProgressResponse>> GetProgressAsync(
        Guid seriesId,
        CancellationToken cancellationToken = default) =>
        apiClient.GetAuthorizedAsync<ReadingProgressResponse>(
            $"/api/library/progress?seriesId={seriesId}",
            cancellationToken);

    public Task<ApiResponse<ReadingProgressResponse>> UpsertProgressAsync(
        UpsertReadingProgressRequest request,
        CancellationToken cancellationToken = default) =>
        apiClient.PutAsync<ReadingProgressResponse>(
            "/api/library/progress",
            request,
            cancellationToken);

    public Task<ApiResponse<IReadOnlyList<ReadingProgressResponse>>> GetHistoryAsync(
        CancellationToken cancellationToken = default) =>
        apiClient.GetAuthorizedAsync<IReadOnlyList<ReadingProgressResponse>>(
            "/api/library/history",
            cancellationToken);

    public Task<ApiResponse<ReadingStatisticsResponse>> GetStatisticsAsync(
        int days,
        int utcOffsetMinutes,
        CancellationToken cancellationToken = default) =>
        apiClient.GetAuthorizedAsync<ReadingStatisticsResponse>(
            $"/api/library/stats?days={days}&utcOffsetMinutes={utcOffsetMinutes}",
            cancellationToken);

    public Task<ApiResponse<IReadOnlyList<CompletedChapterResponse>>> GetCompletedChaptersAsync(
        Guid seriesId,
        CancellationToken cancellationToken = default) =>
        apiClient.GetAuthorizedAsync<IReadOnlyList<CompletedChapterResponse>>(
            $"/api/library/completed-chapters?seriesId={seriesId}",
            cancellationToken);
}
