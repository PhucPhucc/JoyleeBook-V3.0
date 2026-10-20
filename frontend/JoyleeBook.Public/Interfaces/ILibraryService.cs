using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.Library;

namespace JoyleeBook.Public.Interfaces;

public interface ILibraryService
{
    Task<ApiResponse<ReadingProgressResponse>> GetProgressAsync(
        Guid seriesId,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<ReadingProgressResponse>> UpsertProgressAsync(
        UpsertReadingProgressRequest request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<IReadOnlyList<ReadingProgressResponse>>> GetHistoryAsync(
        CancellationToken cancellationToken = default);

    Task<ApiResponse<ReadingStatisticsResponse>> GetStatisticsAsync(
        int days,
        int utcOffsetMinutes,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<IReadOnlyList<CompletedChapterResponse>>> GetCompletedChaptersAsync(
        Guid seriesId,
        CancellationToken cancellationToken = default);
}
