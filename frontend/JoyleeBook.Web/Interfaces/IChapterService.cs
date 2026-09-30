using JoyleeBook.Web.Models.Chapter;
using JoyleeBook.Web.Models.Common;

namespace JoyleeBook.Web.Interfaces;

public interface IChapterService
{
    /// <summary>
    /// Lấy danh sách chương đã xuất bản của một bộ truyện, có tìm kiếm, sắp xếp và phân trang.
    /// GET /api/chapters?seriesId={seriesId}&search={search}&sortDescending={sortDescending}&page={page}&pageSize={pageSize}
    /// </summary>
    Task<ApiResponse<PagedResponse<ChapterSummaryResponse>>> GetPublishedPageBySeriesAsync(
        Guid seriesId,
        string? search = null,
        bool sortDescending = false,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy chi tiết nội dung một chương để đọc.
    /// GET /api/chapters/{chapterId}
    /// </summary>
    Task<ApiResponse<ChapterDetailResponse>> GetChapterDetailByIdAsync(
        Guid chapterId,
        CancellationToken cancellationToken = default);
}
