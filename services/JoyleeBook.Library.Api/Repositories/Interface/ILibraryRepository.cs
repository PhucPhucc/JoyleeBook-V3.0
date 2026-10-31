namespace JoyleeBook.Library.Api.Repositories.Interface;

public interface ILibraryRepository
{
    /// <summary>
    /// Lấy tiến độ đọc của một người dùng theo bộ truyện (Series).
    /// </summary>
    Task<Entities.Library?> GetByUserAndSeriesAsync(Guid userId, Guid seriesId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy toàn bộ danh sách tiến độ đọc / lịch sử đọc của người dùng.
    /// </summary>
    Task<IReadOnlyList<Entities.Library>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Entities.CompletedChapter>> GetCompletedChaptersAsync(
        Guid userId,
        Guid seriesId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy toàn bộ chapter đã hoàn thành của người dùng trên mọi series (dùng cho thống kê).
    /// </summary>
    Task<IReadOnlyList<Entities.CompletedChapter>> GetAllCompletedChaptersAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Thêm mới nếu chưa có hoặc cập nhật tiến độ nếu đã tồn tại bản ghi của (UserId, SeriesId).
    /// </summary>
    Task<Entities.Library> UpsertAsync(
        Entities.Library library,
        bool recordCompletion,
        CancellationToken cancellationToken = default);

    Task<JoyleeBook.Library.Api.DTOs.Response.SystemReadingStatisticsResponse> GetSystemStatisticsAsync(
        DateTime? fromDate,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Guid>> GetReaderUserIdsBySeriesAsync(
        Guid seriesId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy bookmark của người dùng theo bộ truyện (Series).
    /// </summary>
    Task<Entities.Bookmark?> GetBookmarkAsync(Guid userId, Guid seriesId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy toàn bộ danh sách bookmark (danh sách đọc) của người dùng, sắp xếp mới nhất trước.
    /// </summary>
    Task<IReadOnlyList<Entities.Bookmark>> GetBookmarksByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Thêm bookmark cho bộ truyện. Nếu đã tồn tại thì trả về bản ghi hiện có.
    /// </summary>
    Task<Entities.Bookmark> AddBookmarkAsync(Entities.Bookmark bookmark, CancellationToken cancellationToken = default);

    /// <summary>
    /// Xóa bookmark của người dùng cho một bộ truyện.
    /// </summary>
    Task<bool> RemoveBookmarkAsync(Guid userId, Guid seriesId, CancellationToken cancellationToken = default);
}
