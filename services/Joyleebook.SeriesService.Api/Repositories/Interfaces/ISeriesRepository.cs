using Joyleebook.SeriesService.Api.Entities;
using JoyleeBook.SeriesService.Api.DTOs.Responses;
using Microsoft.EntityFrameworkCore.Storage;

namespace JoyleeBook.SeriesService.Api.Repositories.Interfaces;

public interface ISeriesRepository
{
    Task<IReadOnlyList<Series>> GetAllAsync(bool publishedOnly, CancellationToken cancellationToken);
    Task<IReadOnlyList<Guid>> GetPublishedIdsAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<Series>> GetByAuthorIdAsync(Guid authorId, CancellationToken cancellationToken);
    Task<Series?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<Series>> GetPublishedByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);
    Task<IReadOnlyList<Series>> GetPublishedFallbackCandidatesAsync(
        IReadOnlyCollection<Guid> genreIds,
        Guid excludeSeriesId,
        int take,
        CancellationToken cancellationToken);
    Task<Series> CreateAsync(Series series, CancellationToken cancellationToken);
    Task<Series> UpdateAsync(Series series, IEnumerable<Guid>? newGenreIds, CancellationToken cancellationToken);
    Task<SeriesStatisticsResponse> GetStatisticsAsync(DateTime? fromDate, CancellationToken cancellationToken);
    Task DeleteAsync(Series series, CancellationToken cancellationToken);
    Task<bool> ExistsByTitleAsync(Guid authorId, string title, Guid? excludeSeriesId = null, CancellationToken cancellationToken = default);
    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken);
}
