using JoyleeBook.Chapters.Api.Common;
using JoyleeBook.Chapters.Api.DTOs.Requests;
using JoyleeBook.Chapters.Api.DTOs.Response;
using JoyleeBook.Chapters.Api.Entities;

namespace JoyleeBook.Chapters.Api.Services.Interfaces;

public interface IChapterService
{
    Task<Result<PagedResponse<ChapterSummaryResponse>>> GetPageBySeriesAsync(
        Guid seriesId,
        Guid? currentUserId = null,
        bool isAdmin = false,
        string? search = null,
        bool sortDescending = false,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default);

    Task<Result<PagedResponse<ChapterSummaryResponse>>> GetModerationChaptersPageAsync(
        ChapterStatus? status,
        string? search = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<SeriesChapterStatsResponse>>> GetSeriesStatsAsync(
        IReadOnlyCollection<Guid> seriesIds, Guid? currentUserId = null, CancellationToken cancellationToken = default);

    Task<Result<ChapterDetailResponse>> GetChapterDetailByIdAsync(Guid chapterId, Guid? currentUserId = null, CancellationToken cancellationToken = default);

    Task<Result<ChapterDetailResponse>> GetModerationChapterDetailAsync(Guid chapterId, CancellationToken cancellationToken = default);

    Task<Result<ChapterDetailResponse>> GetAuthorChapterDetailAsync(
        Guid chapterId, Guid authorId, bool isAdmin = false, CancellationToken cancellationToken = default);

    Task<Result<ChapterSummaryResponse>> CreateAsync(
        CreateChapterRequest request, Guid authorId, CancellationToken cancellationToken = default);

    Task<Result<ChapterDetailResponse>> UpdateAsync(
        Guid chapterId, UpdateChapterRequest request, Guid currentUserId, CancellationToken cancellationToken = default);

    Task<Result> DeleteAsync(Guid chapterId, Guid currentUserId, bool isAdmin = false, CancellationToken cancellationToken = default);

    Task<Result> PublishAsync(Guid chapterId, Guid currentUserId, bool isAdmin = false, CancellationToken cancellationToken = default);
    Task<Result> UnpublishAsync(Guid chapterId, Guid currentUserId, bool isAdmin = false, CancellationToken cancellationToken = default);
    Task<Result> ApproveAsync(Guid chapterId, Guid reviewerId, CancellationToken cancellationToken = default);
    Task<Result> RejectAsync(Guid chapterId, Guid reviewerId, RejectChapterRequest request, CancellationToken cancellationToken = default);
    Task<Result> LockAsync(Guid chapterId, Guid currentUserId, bool isModerator, CancellationToken cancellationToken = default);
    Task<Result> UnlockAsync(Guid chapterId, Guid currentUserId, bool isModerator, CancellationToken cancellationToken = default);
    Task<Result> ReorderAsync(ReorderChaptersRequest request, Guid currentUserId, CancellationToken cancellationToken = default);
    Task<Result> HideForViolationAsync(Guid chapterId, CancellationToken cancellationToken = default);
    Task<Result> HideSeriesForViolationAsync(Guid seriesId, CancellationToken cancellationToken = default);
    Task<Result<ChapterStatisticsResponse>> GetStatisticsAsync(string? period, CancellationToken cancellationToken = default);
    Task<Result<ExportContentResponse>> GetExportContentAsync(ExportContentRequest request, CancellationToken cancellationToken = default);
}
