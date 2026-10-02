using JoyleeBook.Community.Api.DTOs.Responses;
using JoyleeBook.Community.Api.Entities;

namespace JoyleeBook.Community.Api.Repositories.Interfaces;

public interface IRatingRepository
{
    Task<Rating?> GetByUserAndStoryAsync(Guid storyId, Guid userId, CancellationToken cancellationToken = default);
    Task<StoryRatingSummaryResponse> GetSummaryByStoryAsync(Guid storyId, CancellationToken cancellationToken = default);
    Task AddAsync(Rating rating, CancellationToken cancellationToken = default);
    void Update(Rating rating);
    void Delete(Rating rating);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
