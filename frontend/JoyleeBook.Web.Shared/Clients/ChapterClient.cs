using JoyleeBook.Web.Shared.Clients.Interfaces;
using JoyleeBook.Web.Shared.Models.Chapter;
using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Http;

namespace JoyleeBook.Web.Shared.Clients;

public class ChapterClient : IChapterClient
{
    private readonly IApiClient _apiClient;

    public ChapterClient(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<ApiResponse<PagedResponse<ChapterSummaryResponse>>> GetPublishedPageBySeriesAsync(
        Guid seriesId,
        string? search = null,
        bool sortDescending = false,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var url = $"/api/chapters?seriesId={seriesId}&page={page}&pageSize={pageSize}&sortDescending={sortDescending}";
        if (!string.IsNullOrWhiteSpace(search))
        {
            url += $"&search={Uri.EscapeDataString(search.Trim())}";
        }
        return await _apiClient.GetAsync<PagedResponse<ChapterSummaryResponse>>(url, cancellationToken);
    }

    public async Task<ApiResponse<IReadOnlyList<SeriesChapterStatsResponse>>> GetSeriesStatsAsync(
        IReadOnlyCollection<Guid> seriesIds,
        CancellationToken cancellationToken = default)
    {
        var query = string.Join("&", seriesIds.Select(id => $"seriesIds={id}"));
        return await _apiClient.GetAsync<IReadOnlyList<SeriesChapterStatsResponse>>(
            $"/api/chapters/series-stats?{query}",
            cancellationToken);
    }

    public async Task<ApiResponse<PagedResponse<ChapterSummaryResponse>>> GetAuthorPageBySeriesAsync(
        Guid seriesId,
        string? search = null,
        bool sortDescending = false,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var url = $"/api/chapters?seriesId={seriesId}&page={page}&pageSize={pageSize}&sortDescending={sortDescending}";
        if (!string.IsNullOrWhiteSpace(search))
        {
            url += $"&search={Uri.EscapeDataString(search.Trim())}";
        }
        return await _apiClient.GetAuthorizedAsync<PagedResponse<ChapterSummaryResponse>>(url, cancellationToken);
    }

    public async Task<ApiResponse<ChapterDetailResponse>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.GetAuthorizedAsync<ChapterDetailResponse>($"/api/chapters/{id}", cancellationToken);
    }

    public async Task<ApiResponse<ChapterDetailResponse>> CreateAsync(
        CreateChapterRequest request,
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.PostAsync<ChapterDetailResponse>("/api/chapters", request, cancellationToken);
    }

    public async Task<ApiResponse<ChapterDetailResponse>> UpdateAsync(
        Guid id,
        UpdateChapterRequest request,
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.PutAsync<ChapterDetailResponse>($"/api/chapters/{id}", request, cancellationToken);
    }

    public async Task<ApiResponse<bool>> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.DeleteAsync($"/api/chapters/{id}", cancellationToken);
    }

    public async Task<ApiResponse<bool>> PublishAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.PutNoContentAsync($"/api/chapters/{id}/publish", new { }, cancellationToken);
    }

    public async Task<ApiResponse<bool>> UnpublishAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.PutNoContentAsync($"/api/chapters/{id}/unpublish", new { }, cancellationToken);
    }

    public async Task<ApiResponse<ChapterDetailResponse>> GetChapterDetailByIdAsync(
        Guid chapterId,
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.GetAsync<ChapterDetailResponse>($"/api/chapters/{chapterId}", cancellationToken);
    }

    public async Task<ApiResponse<ChapterDetailResponse>> GetAuthorChapterDetailAsync(
        Guid chapterId,
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.GetAuthorizedAsync<ChapterDetailResponse>($"/api/chapters/{chapterId}/author", cancellationToken);
    }

    public async Task<ApiResponse<bool>> ReorderAsync(
        ReorderChaptersRequest request,
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.PutNoContentAsync("/api/chapters/reorder", request, cancellationToken);
    }

    public async Task<ApiResponse<PagedResponse<ChapterSummaryResponse>>> GetModerationChaptersAsync(
        ChapterStatus? status = null,
        string? search = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var url = $"/api/chapters/moderation?page={page}&pageSize={pageSize}";
        if (status.HasValue)
        {
            url += $"&status={status.Value}";
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            url += $"&search={Uri.EscapeDataString(search.Trim())}";
        }

        return await _apiClient.GetAuthorizedAsync<PagedResponse<ChapterSummaryResponse>>(url, cancellationToken);
    }

    public async Task<ApiResponse<ChapterDetailResponse>> GetModerationChapterDetailAsync(
        Guid chapterId,
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.GetAuthorizedAsync<ChapterDetailResponse>($"/api/chapters/{chapterId}/moderation", cancellationToken);
    }

    public async Task<ApiResponse<bool>> ApproveChapterAsync(
        Guid chapterId,
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.PutNoContentAsync($"/api/chapters/{chapterId}/approve", new { }, cancellationToken);
    }

    public async Task<ApiResponse<bool>> RejectChapterAsync(
        Guid chapterId,
        RejectChapterRequest request,
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.PutNoContentAsync($"/api/chapters/{chapterId}/reject", request, cancellationToken);
    }

    public async Task<ApiResponse<bool>> LockAsync(
        Guid chapterId,
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.PutNoContentAsync($"/api/chapters/{chapterId}/lock", new { }, cancellationToken);
    }

    public async Task<ApiResponse<bool>> UnlockAsync(
        Guid chapterId,
        CancellationToken cancellationToken = default)
    {
        return await _apiClient.PutNoContentAsync($"/api/chapters/{chapterId}/unlock", new { }, cancellationToken);
    }
}
