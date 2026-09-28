using JoyleeBook.Web.Interfaces;
using JoyleeBook.Web.Models.Chapter;
using JoyleeBook.Web.Models.Common;
using JoyleeBook.Web.Services.Common;

namespace JoyleeBook.Web.Services;

public class ChapterService(IApiClient apiClient) : IChapterService
{
    public async Task<ApiResponse<PagedResponse<ChapterSummaryResponse>>> GetPublishedPageBySeriesAsync(
        Guid seriesId,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var url = $"/api/chapters?seriesId={seriesId}&page={page}&pageSize={pageSize}";
        return await apiClient.GetAsync<PagedResponse<ChapterSummaryResponse>>(url, cancellationToken);
    }
}
