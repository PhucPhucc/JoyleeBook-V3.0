using JoyleeBook.StoryService.Api.Entities;

namespace JoyleeBook.StoryService.Api.Repository;

public interface IStoryRepository
{
    Task<IEnumerable<Story>> GetAllStoriesAsync();
    Task<Story?> GetStoryByIdAsync(Guid id);
    Task<Story> CreateStoryAsync(Story story);
    Task<Story?> UpdateStoryAsync(Guid id, Story story);
    Task<bool> DeleteStoryAsync(Story story);
}
