using JoyleeBook.StoryService.Api.Entities;

namespace JoyleeBook.StoryService.Api.Repository;

public interface IStoryRepository
{
    Task<IReadOnlyList<Story>> GetAllStoriesAsync(CancellationToken cancellationToken);
    Task<Story?> GetStoryByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<Story> CreateStoryAsync(Story story, CancellationToken cancellationToken);
    Task<Story?> UpdateStoryAsync(Guid id, Story story, CancellationToken cancellationToken);
    Task<bool> DeleteStoryAsync(Story story, CancellationToken cancellationToken);
}
