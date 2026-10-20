using JoyleeBook.Web.Interfaces;
using JoyleeBook.Web.Models.Chapter;
using JoyleeBook.Web.Models.Common;
using JoyleeBook.Web.Services.Common;

namespace JoyleeBook.Web.Services;

public class ChapterService(IApiClient apiClient) : IChapterService
{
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
        return await apiClient.GetAsync<PagedResponse<ChapterSummaryResponse>>(url, cancellationToken);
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
        return await apiClient.GetAuthorizedAsync<PagedResponse<ChapterSummaryResponse>>(url, cancellationToken);
    }

    public async Task<ApiResponse<ChapterDetailResponse>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await apiClient.GetAuthorizedAsync<ChapterDetailResponse>($"/api/chapters/{id}", cancellationToken);
    }

    public async Task<ApiResponse<ChapterDetailResponse>> CreateAsync(
        CreateChapterRequest request,
        CancellationToken cancellationToken = default)
    {
        return await apiClient.PostAsync<ChapterDetailResponse>("/api/chapters", request, cancellationToken);
    }

    public async Task<ApiResponse<ChapterDetailResponse>> UpdateAsync(
        Guid id,
        UpdateChapterRequest request,
        CancellationToken cancellationToken = default)
    {
        return await apiClient.PutAsync<ChapterDetailResponse>($"/api/chapters/{id}", request, cancellationToken);
    }

    public async Task<ApiResponse<bool>> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await apiClient.DeleteAsync($"/api/chapters/{id}", cancellationToken);
    }

    public async Task<ApiResponse<bool>> PublishAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await apiClient.PutNoContentAsync($"/api/chapters/{id}/publish", new { }, cancellationToken);
    }

    public async Task<ApiResponse<bool>> UnpublishAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await apiClient.PutNoContentAsync($"/api/chapters/{id}/unpublish", new { }, cancellationToken);
    }

    public async Task<ApiResponse<bool>> LockAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await apiClient.PutNoContentAsync($"/api/chapters/{id}/lock", new { }, cancellationToken);
    }

    public async Task<ApiResponse<bool>> UnlockAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await apiClient.PutNoContentAsync($"/api/chapters/{id}/unlock", new { }, cancellationToken);
    }

    public async Task<ApiResponse<ChapterDetailResponse>> GetChapterDetailByIdAsync(
        Guid chapterId,
        CancellationToken cancellationToken = default)
    {
        return await apiClient.GetAsync<ChapterDetailResponse>($"/api/chapters/{chapterId}", cancellationToken);
    }

    public async Task<ApiResponse<ChapterDetailResponse>> GetAuthorChapterDetailAsync(
        Guid chapterId,
        CancellationToken cancellationToken = default)
    {
        return await apiClient.GetAuthorizedAsync<ChapterDetailResponse>($"/api/chapters/{chapterId}/author", cancellationToken);
    }

    public async Task<ApiResponse<bool>> ReorderAsync(
        ReorderChaptersRequest request,
        CancellationToken cancellationToken = default)
    {
        return await apiClient.PutNoContentAsync("/api/chapters/reorder", request, cancellationToken);
    }
}
