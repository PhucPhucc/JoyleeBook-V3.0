using JoyleeBook.Chapters.Api.Data;
using JoyleeBook.Chapters.Api.Entities;
using JoyleeBook.Chapters.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.Chapters.Api.Repositories;

public sealed class ChapterRepository(ChaptersDbContext dbContext) : IChapterRepository
{
    public async Task<(IReadOnlyList<Chapter> Items, int TotalCount)> GetPageBySeriesAsync(
        Guid seriesId,
        Guid? currentUserId = null,
        string? search = null,
        bool sortDescending = false,
        int skip = 0,
        int take = 20,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Chapters
            .AsNoTracking()
            .Where(c => c.SeriesId == seriesId
                     && c.DeletedAt == null
                     && (c.Status == ChapterStatus.Published || (currentUserId.HasValue && c.AuthorId == currentUserId.Value)));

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

    public async Task AddAsync(Chapter chapter, CancellationToken cancellationToken = default)
    {
        await dbContext.Chapters.AddAsync(chapter, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Chapter chapter, CancellationToken cancellationToken = default)
    {
        dbContext.Chapters.Update(chapter);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Chapter?> GetChapterAsyncById(Guid chapterId, bool publishedOnly = true, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Chapters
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
        var query = dbContext.Chapters
        .AsNoTracking()
        .Where(
            c => c.SeriesId == seriesId
            && c.DeletedAt == null
            && (c.Status == ChapterStatus.Published || (currentUserId.HasValue && c.AuthorId == currentUserId.Value)));

        return await query.CountAsync(cancellationToken);
    }
}
