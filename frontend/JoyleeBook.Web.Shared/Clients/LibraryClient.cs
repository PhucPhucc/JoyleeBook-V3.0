using JoyleeBook.Web.Shared.Clients.Interfaces;
using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Library;
using JoyleeBook.Web.Shared.Http;

namespace JoyleeBook.Web.Shared.Clients;

public sealed class LibraryClient : ILibraryClient
{
    private readonly IApiClient _apiClient;

    public LibraryClient(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public Task<ApiResponse<ReadingProgressResponse>> GetProgressAsync(
        Guid seriesId,
        CancellationToken cancellationToken = default) =>
        _apiClient.GetAuthorizedAsync<ReadingProgressResponse>(
            $"/api/library/progress?seriesId={seriesId}",
            cancellationToken);

    public Task<ApiResponse<ReadingProgressResponse>> UpsertProgressAsync(
        UpsertReadingProgressRequest request,
        CancellationToken cancellationToken = default) =>
        _apiClient.PutAsync<ReadingProgressResponse>(
            "/api/library/progress",
            request,
            cancellationToken);

    public Task<ApiResponse<IReadOnlyList<ReadingProgressResponse>>> GetHistoryAsync(
        CancellationToken cancellationToken = default) =>
        _apiClient.GetAuthorizedAsync<IReadOnlyList<ReadingProgressResponse>>(
            "/api/library/history",
            cancellationToken);

    public Task<ApiResponse<ReadingStatisticsResponse>> GetStatisticsAsync(
        int days,
        int utcOffsetMinutes,
        CancellationToken cancellationToken = default) =>
        _apiClient.GetAuthorizedAsync<ReadingStatisticsResponse>(
            $"/api/library/stats?days={days}&utcOffsetMinutes={utcOffsetMinutes}",
            cancellationToken);

    public Task<ApiResponse<IReadOnlyList<CompletedChapterResponse>>> GetCompletedChaptersAsync(
        Guid seriesId,
        CancellationToken cancellationToken = default) =>
        _apiClient.GetAuthorizedAsync<IReadOnlyList<CompletedChapterResponse>>(
            $"/api/library/completed-chapters?seriesId={seriesId}",
            cancellationToken);

    public Task<ApiResponse<BookmarkedSeriesResponse>> BookmarkSeriesAsync(
        Guid seriesId,
        CancellationToken cancellationToken = default) =>
        _apiClient.PostAsync<BookmarkedSeriesResponse>(
            "/api/library/bookmarks",
            new BookmarkSeriesRequest(seriesId),
            cancellationToken);

    public Task<ApiResponse<bool>> UnbookmarkSeriesAsync(
        Guid seriesId,
        CancellationToken cancellationToken = default) =>
        _apiClient.DeleteAsync(
            $"/api/library/bookmarks/{seriesId}",
            cancellationToken);

    public Task<ApiResponse<IReadOnlyList<BookmarkedSeriesResponse>>> GetReadingListAsync(
        CancellationToken cancellationToken = default) =>
        _apiClient.GetAuthorizedAsync<IReadOnlyList<BookmarkedSeriesResponse>>(
            "/api/library/bookmarks",
            cancellationToken);

    public Task<ApiResponse<BookmarkStatusResponse>> GetBookmarkStatusAsync(
        Guid seriesId,
        CancellationToken cancellationToken = default) =>
        _apiClient.GetAuthorizedAsync<BookmarkStatusResponse>(
            $"/api/library/bookmarks/{seriesId}/status",
            cancellationToken);
}
