using JoyleeBook.Web.Models.Chapter;
using JoyleeBook.Web.Models.Common;

namespace JoyleeBook.Web.Interfaces;

public interface IChapterService
{
    /// <summary>
    /// Lấy danh sách chương đã xuất bản của một bộ truyện, có phân trang.
    /// GET /api/chapters?seriesId={seriesId}&page={page}&pageSize={pageSize}
    /// </summary>
    Task<ApiResponse<PagedResponse<ChapterSummaryResponse>>> GetPublishedPageBySeriesAsync(
        Guid seriesId,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default);
}
