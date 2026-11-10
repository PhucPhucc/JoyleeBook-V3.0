using Microsoft.EntityFrameworkCore;
using JoyleeBook.SeriesService.Api.Data;
using JoyleeBook.SeriesService.Api.Repositories.Interfaces;
using Joyleebook.SeriesService.Api.Entities;
using JoyleeBook.SeriesService.Api.Entities;
using JoyleeBook.SeriesService.Api.DTOs.Responses;
using Microsoft.EntityFrameworkCore.Storage;

namespace JoyleeBook.SeriesService.Api.Repositories;

public class SeriesRepository : ISeriesRepository
{
    private readonly SeriesDbContext _dbContext;

    public SeriesRepository(SeriesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Series>> GetAllAsync(bool publishedOnly, CancellationToken cancellationToken)
    {
        return await _dbContext.Series
            .AsNoTracking()
            .Where(s => !s.IsDeleted && (!publishedOnly || s.IsPublish))
            .Include(s => s.SeriesGenres)
                .ThenInclude(sg => sg.Genre)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> GetPublishedIdsAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Series
            .AsNoTracking()
            .Where(s => !s.IsDeleted && s.IsPublish)
            .Select(s => s.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Series>> GetByAuthorIdAsync(Guid authorId, CancellationToken cancellationToken)
    {
        return await _dbContext.Series
            .AsNoTracking()
            .Where(s => s.AuthorId == authorId && !s.IsDeleted)
            .Include(s => s.SeriesGenres)
                .ThenInclude(sg => sg.Genre)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<Series?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _dbContext.Series
            .Include(s => s.SeriesGenres)
                .ThenInclude(sg => sg.Genre)
            .FirstOrDefaultAsync(s => s.Id == id && !s.IsDeleted, cancellationToken);
    }

    public async Task<IReadOnlyList<Series>> GetPublishedByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken)
    {
        return await _dbContext.Series
            .AsNoTracking()
            .Where(s => ids.Contains(s.Id) && s.IsPublish && !s.IsDeleted)
            .Include(s => s.SeriesGenres)
                .ThenInclude(sg => sg.Genre)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Series>> GetPublishedFallbackCandidatesAsync(
        IReadOnlyCollection<Guid> genreIds,
        Guid excludeSeriesId,
        int take,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.Series
            .AsNoTracking()
            .Where(s => s.Id != excludeSeriesId && s.IsPublish && !s.IsDeleted);

        if (genreIds.Count > 0)
        {
            query = query.Where(s => s.SeriesGenres.Any(sg => genreIds.Contains(sg.GenreId)));
        }

        return await query
            .Include(s => s.SeriesGenres)
                .ThenInclude(sg => sg.Genre)
            .OrderByDescending(s => s.UpdatedAt)
            .Take(Math.Max(1, take))
            .ToListAsync(cancellationToken);
    }

    public async Task<Series> CreateAsync(Series series, CancellationToken cancellationToken)
    {
        _dbContext.Series.Add(series);
        await _dbContext.SaveChangesAsync(cancellationToken);

        if (series.SeriesGenres.Count > 0)
        {
            await _dbContext.Entry(series)
                .Collection(s => s.SeriesGenres)
                .Query()
                .Include(sg => sg.Genre)
                .LoadAsync(cancellationToken);
        }

        return series;
    }

    public async Task<Series> UpdateAsync(Series series, IEnumerable<Guid>? newGenreIds, CancellationToken cancellationToken)
    {
        if (newGenreIds != null)
        {
            var targetIds = newGenreIds.Distinct().ToHashSet();
            var currentIds = series.SeriesGenres.Select(sg => sg.GenreId).ToHashSet();

            var toRemove = series.SeriesGenres.Where(sg => !targetIds.Contains(sg.GenreId)).ToList();
            foreach (var item in toRemove)
            {
                series.SeriesGenres.Remove(item);
            }

            var toAdd = targetIds.Where(gid => !currentIds.Contains(gid));
            foreach (var gid in toAdd)
            {
                series.SeriesGenres.Add(new SeriesGenre { SeriesId = series.Id, GenreId = gid });
            }
        }

        _dbContext.Series.Update(series);
        await _dbContext.SaveChangesAsync(cancellationToken);

        if (series.SeriesGenres.Count > 0)
        {
            await _dbContext.Entry(series)
                .Collection(s => s.SeriesGenres)
                .Query()
                .Include(sg => sg.Genre)
                .LoadAsync(cancellationToken);
        }

        return series;
    }

    public async Task<SeriesStatisticsResponse> GetStatisticsAsync(DateTime? fromDate, CancellationToken cancellationToken)
    {
        var stats = await _dbContext.Series
            .Where(s => !s.IsDeleted)
            .GroupBy(_ => 1)
            .Select(g => new SeriesStatisticsResponse(
                g.Count(),
                g.Count(s => s.IsPublish),
                g.Count(s => !s.IsPublish),
                g.Count(s => s.Status == StatusEnum.Completed),
                g.Count(s => s.Status == StatusEnum.Ongoing),
                fromDate.HasValue ? g.Count(s => s.CreatedAt >= fromDate.Value) : g.Count()
            ))
            .SingleOrDefaultAsync(cancellationToken);

        return stats ?? new SeriesStatisticsResponse(0, 0, 0, 0, 0, 0);
    }

    public async Task DeleteAsync(Series series, CancellationToken cancellationToken)
    {
        series.IsDeleted = true;
        series.UpdatedAt = DateTime.UtcNow;
        _dbContext.Series.Update(series);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> ExistsByTitleAsync(Guid authorId, string title, Guid? excludeSeriesId = null, CancellationToken cancellationToken = default)
    {
        var normalized = title.Trim();
        var query = _dbContext.Series
            .AsNoTracking()
            .Where(s => s.AuthorId == authorId && !s.IsDeleted && s.Title == normalized);

        if (excludeSeriesId.HasValue)
        {
            query = query.Where(s => s.Id != excludeSeriesId.Value);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken) =>
        _dbContext.Database.BeginTransactionAsync(cancellationToken);
}
