using JoyleeBook.Library.Api.Common;
using JoyleeBook.Library.Api.DTOs.Request;
using JoyleeBook.Library.Api.DTOs.Response;

namespace JoyleeBook.Library.Api.Services.Interfaces;

public interface ILibraryService
{
    Task<Result<ReadingProgressResponse>> GetProgressAsync(Guid userId, Guid seriesId, CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<ReadingProgressResponse>>> GetHistoryAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<CompletedChapterResponse>>> GetCompletedChaptersAsync(
        Guid userId,
        Guid seriesId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Thống kê đọc của người dùng. Ngày được tính theo múi giờ <paramref name="utcOffsetMinutes"/> (phút lệch so với UTC, VN = 420).
    /// </summary>
    Task<Result<ReadingStatisticsResponse>> GetStatisticsAsync(
        Guid userId,
        int days,
        int utcOffsetMinutes,
        CancellationToken cancellationToken = default);

    Task<Result<ReadingProgressResponse>> UpsertProgressAsync(Guid userId, UpsertReadingProgressRequest request, CancellationToken cancellationToken = default);

    Task<Result<SystemReadingStatisticsResponse>> GetSystemStatisticsAsync(string? period, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Guid>> GetReadersBySeriesIdAsync(Guid seriesId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Đánh dấu (bookmark) một bộ truyện cho người dùng.
    /// </summary>
    Task<Result<BookmarkedSeriesResponse>> BookmarkSeriesAsync(Guid userId, Guid seriesId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Hủy đánh dấu (unbookmark) một bộ truyện.
    /// </summary>
    Task<Result> UnbookmarkSeriesAsync(Guid userId, Guid seriesId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy danh sách truyện đã đánh dấu (Tủ sách / Reading list) của người dùng.
    /// </summary>
    Task<Result<IReadOnlyList<BookmarkedSeriesResponse>>> GetReadingListAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy trạng thái đánh dấu của một bộ truyện cho người dùng.
    /// </summary>
    Task<Result<BookmarkStatusResponse>> GetBookmarkStatusAsync(Guid userId, Guid seriesId, CancellationToken cancellationToken = default);
}

