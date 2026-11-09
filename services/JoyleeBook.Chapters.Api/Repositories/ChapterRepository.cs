using JoyleeBook.Chapters.Api.Data;
using JoyleeBook.Chapters.Api.Entities;
using JoyleeBook.Chapters.Api.Repositories.Interfaces;
using JoyleeBook.Chapters.Api.DTOs.Response;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace JoyleeBook.Chapters.Api.Repositories;

public sealed class ChapterRepository : IChapterRepository
{
    private readonly ChaptersDbContext _dbContext;

    public ChapterRepository(ChaptersDbContext dbContext)
    {
        _dbContext = dbContext;
    }
    public async Task<(IReadOnlyList<Chapter> Items, int TotalCount)> GetPageBySeriesAsync(
        Guid seriesId,
        Guid? currentUserId = null,
        bool isAdmin = false,
        string? search = null,
        bool sortDescending = false,
        int skip = 0,
        int take = 20,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Chapters
            .AsNoTracking()
            .Where(c => c.SeriesId == seriesId
                     && c.DeletedAt == null
                     && (isAdmin || c.Status == ChapterStatus.Published || (currentUserId.HasValue && c.AuthorId == currentUserId.Value)));

        if (!string.IsNullOrWhiteSpace(search))
        {
            var trimmed = search.Trim();
            if (int.TryParse(trimmed, out var sortOrder))
            {
                query = query.Where(c => c.Title.Contains(trimmed) || c.SortOrder == sortOrder);
            }
            else
            {
                query = query.Where(c => c.Title.Contains(trimmed));
            }
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var orderedQuery = sortDescending
            ? query.OrderByDescending(c => c.SortOrder).ThenByDescending(c => c.CreatedAt)
            : query.OrderBy(c => c.SortOrder).ThenBy(c => c.CreatedAt);

        var items = await orderedQuery
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<(IReadOnlyList<Chapter> Items, int TotalCount)> GetModerationPageAsync(
        ChapterStatus? status,
        string? search = null,
        int skip = 0,
        int take = 20,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Chapters
            .AsNoTracking()
            .Where(c => c.DeletedAt == null);

        if (status.HasValue)
        {
            query = query.Where(c => c.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var trimmed = search.Trim();
            if (int.TryParse(trimmed, out var sortOrder))
            {
                query = query.Where(c => c.Title.Contains(trimmed) || c.SortOrder == sortOrder);
            }
            else
            {
                query = query.Where(c => c.Title.Contains(trimmed));
            }
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(c => c.UpdatedAt)
            .ThenByDescending(c => c.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task AddAsync(Chapter chapter, CancellationToken cancellationToken = default)
    {
        await _dbContext.Chapters.AddAsync(chapter, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Chapter chapter, CancellationToken cancellationToken = default)
    {
        _dbContext.Chapters.Update(chapter);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Chapter?> GetChapterAsyncById(Guid chapterId, bool publishedOnly = true, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Chapters
        .AsNoTracking()
        .Where(c => c.Id == chapterId && c.DeletedAt == null);

        if (publishedOnly)
        {
            query = query.Where(c => c.Status == ChapterStatus.Published);
        }

        return await query.FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<int> GetTotalChaptersBySeriesIdAsync(Guid seriesId, Guid? currentUserId = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Chapters
        .AsNoTracking()
        .Where(
            c => c.SeriesId == seriesId
            && c.DeletedAt == null
            && (c.Status == ChapterStatus.Published || (currentUserId.HasValue && c.AuthorId == currentUserId.Value)));

        return await query.CountAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SeriesChapterStatsResponse>> GetSeriesStatsAsync(
        IReadOnlyCollection<Guid> seriesIds, Guid? currentUserId = null, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Chapters
            .AsNoTracking()
            .Where(c => seriesIds.Contains(c.SeriesId)
                && c.DeletedAt == null
                && (c.Status == ChapterStatus.Published || (currentUserId.HasValue && c.AuthorId == currentUserId.Value)))
            .GroupBy(c => c.SeriesId)
            .Select(g => new SeriesChapterStatsResponse(
                g.Key,
                g.Count(c => c.Status == ChapterStatus.Published),
                g.Count()))
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> ExistsSortOrderAsync(Guid seriesId, int sortOrder, Guid? excludeChapterId = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Chapters
            .AsNoTracking()
            .Where(c => c.SeriesId == seriesId && c.DeletedAt == null && c.SortOrder == sortOrder);

        if (excludeChapterId.HasValue)
        {
            query = query.Where(c => c.Id != excludeChapterId.Value);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public async Task<int> GetNextSortOrderAsync(Guid seriesId, CancellationToken cancellationToken = default)
    {
        var maxSortOrder = await _dbContext.Chapters
            .AsNoTracking()
            .Where(c => c.SeriesId == seriesId && c.DeletedAt == null)
            .Select(c => (int?)c.SortOrder)
            .MaxAsync(cancellationToken);

        return (maxSortOrder ?? 0) + 1;
    }

    public async Task<IReadOnlyList<Chapter>> GetChaptersByIdsAsync(IEnumerable<Guid> chapterIds, CancellationToken cancellationToken = default)
    {
        var idList = chapterIds.ToList();
        return await _dbContext.Chapters
            .Where(c => idList.Contains(c.Id) && c.DeletedAt == null)
            .ToListAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<Chapter> Items, int TotalPublished)> GetPublishedForExportAsync(
        Guid seriesId,
        IReadOnlyCollection<Guid>? chapterIds,
        int take,
        CancellationToken cancellationToken = default)
    {
        var published = _dbContext.Chapters
            .AsNoTracking()
            .Where(c => c.SeriesId == seriesId && c.DeletedAt == null && c.Status == ChapterStatus.Published);

        var totalPublished = await published.CountAsync(cancellationToken);

        var query = published;
        if (chapterIds is { Count: > 0 })
        {
            var idList = chapterIds.ToList();
            query = query.Where(c => idList.Contains(c.Id));
        }

        // Lấy dư một bản ghi để caller biết danh sách đã bị cắt.
        var items = await query
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.CreatedAt)
            .Take(take + 1)
            .ToListAsync(cancellationToken);

        return (items, totalPublished);
    }

    public async Task<IReadOnlyList<(Guid ChapterId, int SortOrder)>> GetSortOrdersBySeriesAsync(Guid seriesId, CancellationToken cancellationToken = default)
    {
        var items = await _dbContext.Chapters
            .AsNoTracking()
            .Where(c => c.SeriesId == seriesId && c.DeletedAt == null)
            .Select(c => new { c.Id, c.SortOrder })
            .ToListAsync(cancellationToken);
        return items.Select(c => (c.Id, c.SortOrder)).ToList();
    }

    public async Task UpdateSortOrdersAsync(IReadOnlyList<(Guid ChapterId, int SortOrder)> reorderedItems, CancellationToken cancellationToken = default)
    {
        var ids = reorderedItems.Select(x => x.ChapterId).ToList();
        var chapters = await _dbContext.Chapters
            .Where(c => ids.Contains(c.Id) && c.DeletedAt == null)
            .ToListAsync(cancellationToken);

        var lookup = reorderedItems.ToDictionary(x => x.ChapterId, x => x.SortOrder);
        var now = DateTime.UtcNow;

        foreach (var ch in chapters)
        {
            if (lookup.TryGetValue(ch.Id, out var newSortOrder) && ch.SortOrder != newSortOrder)
            {
                ch.SortOrder = newSortOrder;
                ch.UpdatedAt = now;
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<ChapterStatisticsResponse> GetStatisticsAsync(DateTime? fromDate, CancellationToken cancellationToken = default)
    {
        var stats = await _dbContext.Chapters
            .Where(c => c.DeletedAt == null)
            .GroupBy(_ => 1)
            .Select(g => new ChapterStatisticsResponse(
                g.Count(),
                g.Count(c => c.Status == ChapterStatus.Published),
                g.Count(c => c.Status == ChapterStatus.Pending),
                g.Count(c => c.Status == ChapterStatus.Draft),
                fromDate.HasValue ? g.Count(c => c.CreatedAt >= fromDate.Value) : g.Count()
            ))
            .SingleOrDefaultAsync(cancellationToken);

        return stats ?? new ChapterStatisticsResponse(0, 0, 0, 0, 0);
    }

    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default) =>
        _dbContext.Database.BeginTransactionAsync(cancellationToken);

    public Task<int> LockBySeriesAsync(Guid seriesId, DateTime updatedAt, CancellationToken cancellationToken = default) =>
        _dbContext.Chapters
            .Where(c => c.SeriesId == seriesId
                && c.DeletedAt == null
                && c.Status != ChapterStatus.Locked)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(c => c.Status, ChapterStatus.Locked)
                .SetProperty(c => c.UpdatedAt, updatedAt), cancellationToken);
}
