using JoyleeBook.Export.Api.Common;

namespace JoyleeBook.Export.Api.Services.Interfaces;

public sealed record SeriesSummary(
    Guid Id,
    string Title,
    string Description,
    string? CoverImageUrl,
    int Status,
    IReadOnlyList<string> Genres,
    DateTime UpdatedAt);

public interface ISeriesCatalogClient
{
    // Gọi ẩn danh: Series trả 404 cho truyện chưa xuất bản/đã xóa nên Export không bao giờ xuất được truyện ẩn.
    Task<Result<SeriesSummary>> GetPublishedSeriesAsync(Guid seriesId, CancellationToken cancellationToken = default);
}
