using JoyleeBook.SeriesService.Api.Data;
using JoyleeBook.SeriesService.Api.Entities;
using JoyleeBook.SeriesService.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.SeriesService.Api.Repositories;

public class GenreRepository : IGenreRepository
{
    private readonly SeriesDbContext _dbContext;

    public GenreRepository(SeriesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Genre>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Genres
            .AsNoTracking()
            .Where(g => !g.IsDeleted)
            .OrderBy(g => g.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Genre?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _dbContext.Genres
            .FirstOrDefaultAsync(g => g.Id == id && !g.IsDeleted, cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> GetExistingIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken)
    {
        var distinctIds = ids.Distinct().ToList();
        return await _dbContext.Genres
            .AsNoTracking()
            .Where(g => !g.IsDeleted && distinctIds.Contains(g.Id))
            .Select(g => g.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> ExistsByNameAsync(string name, Guid? excludeId, CancellationToken cancellationToken)
    {
        return await _dbContext.Genres
            .AnyAsync(g => g.Name == name && !g.IsDeleted && (excludeId == null || g.Id != excludeId), cancellationToken);
    }

    public async Task<Genre> CreateAsync(Genre genre, CancellationToken cancellationToken)
    {
        _dbContext.Genres.Add(genre);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return genre;
    }

    public async Task<Genre> UpdateAsync(Genre genre, CancellationToken cancellationToken)
    {
        _dbContext.Genres.Update(genre);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return genre;
    }

    public async Task DeleteAsync(Genre genre, CancellationToken cancellationToken)
    {
        genre.IsDeleted = true;
        genre.UpdatedAt = DateTime.UtcNow;
        _dbContext.Genres.Update(genre);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
