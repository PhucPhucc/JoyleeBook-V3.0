using JoyleeBook.Chapters.Api.Data;
using JoyleeBook.Chapters.Api.Entities;
using JoyleeBook.Chapters.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.Chapters.Api.Repositories;

public sealed class ChapterRepository(ChaptersDbContext dbContext) : IChapterRepository
{
    public async Task<(IReadOnlyList<Chapter> Items, int TotalCount)> GetPublishedPageBySeriesAsync(
        Guid seriesId, int skip, int take, CancellationToken cancellationToken)
    {
        var query = dbContext.Chapters
            .AsNoTracking()
            .Where(c => c.SeriesId == seriesId
                     && c.DeletedAt == null
                     && c.PublishedAt != null);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.CreatedAt)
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
}
