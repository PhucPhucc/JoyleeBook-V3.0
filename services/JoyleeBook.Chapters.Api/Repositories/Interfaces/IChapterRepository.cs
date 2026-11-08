using JoyleeBook.Chapters.Api.DTOs.Response;
using JoyleeBook.Chapters.Api.Entities;
using Microsoft.EntityFrameworkCore.Storage;

namespace JoyleeBook.Chapters.Api.Repositories.Interfaces;

public interface IChapterRepository
{
    Task<(IReadOnlyList<Chapter> Items, int TotalCount)>
    GetPageBySeriesAsync(
        Guid seriesId,
        Guid? currentUserId = null,
        bool isAdmin = false,
        string? search = null,
        bool sortDescending = false,
        int skip = 0,
        int take = 20,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<Chapter> Items, int TotalCount)>
    GetModerationPageAsync(
        ChapterStatus? status,
        string? search = null,
        int skip = 0,
        int take = 20,
        CancellationToken cancellationToken = default);

    Task AddAsync(Chapter chapter, CancellationToken cancellationToken = default);
    Task UpdateAsync(Chapter chapter, CancellationToken cancellationToken = default);

    Task<Chapter?> GetChapterAsyncById(Guid chapterId, bool publishedOnly = true, CancellationToken cancellationToken = default);
    Task<int> GetTotalChaptersBySeriesIdAsync(Guid seriesId, Guid? currentUserId = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SeriesChapterStatsResponse>> GetSeriesStatsAsync(
        IReadOnlyCollection<Guid> seriesIds, Guid? currentUserId = null, CancellationToken cancellationToken = default);
    Task<bool> ExistsSortOrderAsync(Guid seriesId, int sortOrder, Guid? excludeChapterId = null, CancellationToken cancellationToken = default);
    Task<int> GetNextSortOrderAsync(Guid seriesId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Chapter>> GetChaptersByIdsAsync(IEnumerable<Guid> chapterIds, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Chapter> Items, int TotalPublished)> GetPublishedForExportAsync(
        Guid seriesId, IReadOnlyCollection<Guid>? chapterIds, int take, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<(Guid ChapterId, int SortOrder)>> GetSortOrdersBySeriesAsync(Guid seriesId, CancellationToken cancellationToken = default);
    Task UpdateSortOrdersAsync(IReadOnlyList<(Guid ChapterId, int SortOrder)> reorderedItems, CancellationToken cancellationToken = default);
    Task<JoyleeBook.Chapters.Api.DTOs.Response.ChapterStatisticsResponse> GetStatisticsAsync(DateTime? fromDate, CancellationToken cancellationToken = default);
    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
    Task<int> LockBySeriesAsync(Guid seriesId, DateTime updatedAt, CancellationToken cancellationToken = default);
}
