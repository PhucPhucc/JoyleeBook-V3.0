using Microsoft.EntityFrameworkCore;
using JoyleeBook.SeriesService.Api.Data;
using JoyleeBook.SeriesService.Api.Repositories.Interfaces;
using Joyleebook.SeriesService.Api.Entities;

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
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Series>> GetByAuthorIdAsync(Guid authorId, CancellationToken cancellationToken)
    {
        return await _dbContext.Series
            .AsNoTracking()
            .Where(s => s.AuthorId == authorId && !s.IsDeleted)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<Series?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _dbContext.Series
            .FirstOrDefaultAsync(s => s.Id == id && !s.IsDeleted, cancellationToken);
    }

    public async Task<Series> CreateAsync(Series series, CancellationToken cancellationToken)
    {
        _dbContext.Series.Add(series);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return series;
    }

    public async Task<Series> UpdateAsync(Series series, CancellationToken cancellationToken)
    {
        _dbContext.Series.Update(series);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return series;
    }

    public async Task DeleteAsync(Series series, CancellationToken cancellationToken)
    {
        series.IsDeleted = true;
        series.UpdatedAt = DateTime.UtcNow;
        _dbContext.Series.Update(series);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
