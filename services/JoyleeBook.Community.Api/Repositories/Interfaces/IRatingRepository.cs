using JoyleeBook.Community.Api.DTOs.Responses;
using JoyleeBook.Community.Api.Entities;

namespace JoyleeBook.Community.Api.Repositories.Interfaces;

public interface IRatingRepository
{
    Task<Rating?> GetByUserAndSeriesAsync(Guid seriesId, Guid userId, CancellationToken cancellationToken = default);
    Task<SeriesRatingSummaryResponse> GetSummaryBySeriesAsync(Guid seriesId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SeriesRatingBriefResponse>> GetBriefsBySeriesAsync(IReadOnlyCollection<Guid> seriesIds, CancellationToken cancellationToken = default);
    Task AddAsync(Rating rating, CancellationToken cancellationToken = default);
    void Update(Rating rating);
    void Delete(Rating rating);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
