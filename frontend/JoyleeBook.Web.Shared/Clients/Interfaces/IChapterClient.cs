using JoyleeBook.Web.Shared.Models.Chapter;
using JoyleeBook.Web.Shared.Models.Common;

namespace JoyleeBook.Web.Shared.Clients.Interfaces;

public interface IChapterClient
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
    /// Đếm chương của nhiều bộ truyện, tối đa 100 Id mỗi lần.
    /// GET /api/chapters/series-stats?seriesIds={id}&amp;seriesIds={id}
    /// </summary>
    Task<ApiResponse<IReadOnlyList<SeriesChapterStatsResponse>>> GetSeriesStatsAsync(
        IReadOnlyCollection<Guid> seriesIds,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy danh sách chương của tác giả (bao gồm nháp, chờ duyệt, xuất bản).
    /// GET /api/chapters?seriesId={seriesId}
    /// </summary>
    Task<ApiResponse<PagedResponse<ChapterSummaryResponse>>> GetAuthorPageBySeriesAsync(
        Guid seriesId,
        string? search = null,
        bool sortDescending = false,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy chi tiết một chương cụ thể.
    /// GET /api/chapters/{id}
    /// </summary>
    Task<ApiResponse<ChapterDetailResponse>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy chi tiết chương dành riêng cho tác giả quản lý.
    /// GET /api/chapters/{chapterId}/author
    /// </summary>
    Task<ApiResponse<ChapterDetailResponse>> GetAuthorChapterDetailAsync(
        Guid chapterId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Tạo chương mới (dành cho quản trị viên).
    /// POST /api/chapters
    /// </summary>
    Task<ApiResponse<ChapterDetailResponse>> CreateAsync(
        CreateChapterRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Cập nhật thông tin chương (dành cho quản trị viên).
    /// PUT /api/chapters/{id}
    /// </summary>
    Task<ApiResponse<ChapterDetailResponse>> UpdateAsync(
        Guid id,
        UpdateChapterRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Xóa chương (dành cho quản trị viên).
    /// DELETE /api/chapters/{id}
    /// </summary>
    Task<ApiResponse<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ApiResponse<bool>> PublishAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApiResponse<bool>> UnpublishAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy chi tiết nội dung một chương để đọc.
    /// GET /api/chapters/{chapterId}
    /// </summary>
    Task<ApiResponse<ChapterDetailResponse>> GetChapterDetailByIdAsync(
        Guid chapterId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Thay đổi thứ tự sắp xếp các chương của bộ truyện.
    /// PUT /api/chapters/reorder
    /// </summary>
    Task<ApiResponse<bool>> ReorderAsync(
        ReorderChaptersRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy danh sách chương dành cho kiểm duyệt viên.
    /// GET /api/chapters/moderation
    /// </summary>
    Task<ApiResponse<PagedResponse<ChapterSummaryResponse>>> GetModerationChaptersAsync(
        ChapterStatus? status = null,
        string? search = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy chi tiết chương dành cho kiểm duyệt viên.
    /// GET /api/chapters/{chapterId}/moderation
    /// </summary>
    Task<ApiResponse<ChapterDetailResponse>> GetModerationChapterDetailAsync(
        Guid chapterId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Phê duyệt chương.
    /// PUT /api/chapters/{chapterId}/approve
    /// </summary>
    Task<ApiResponse<bool>> ApproveChapterAsync(
        Guid chapterId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Từ chối chương kèm lý do.
    /// PUT /api/chapters/{chapterId}/reject
    /// </summary>
    Task<ApiResponse<bool>> RejectChapterAsync(
        Guid chapterId,
        RejectChapterRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Khóa chương truyện.
    /// PUT /api/chapters/{chapterId}/lock
    /// </summary>
    Task<ApiResponse<bool>> LockAsync(
        Guid chapterId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Mở khóa chương truyện.
    /// PUT /api/chapters/{chapterId}/unlock
    /// </summary>
    Task<ApiResponse<bool>> UnlockAsync(
        Guid chapterId,
        CancellationToken cancellationToken = default);
}
