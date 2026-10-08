using JoyleeBook.SeriesService.Api.Entities;

namespace JoyleeBook.SeriesService.Api.Repositories.Interfaces;

public interface IGenreRepository
{
    Task<IReadOnlyList<Genre>> GetAllAsync(CancellationToken cancellationToken);
    Task<Genre?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<Guid>> GetExistingIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken);
    Task<bool> ExistsByNameAsync(string name, Guid? excludeId, CancellationToken cancellationToken);
    Task<Genre> CreateAsync(Genre genre, CancellationToken cancellationToken);
    Task<Genre> UpdateAsync(Genre genre, CancellationToken cancellationToken);
    Task DeleteAsync(Genre genre, CancellationToken cancellationToken);
}
