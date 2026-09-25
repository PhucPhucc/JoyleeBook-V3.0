using JoyleeBook.StoryService.Api.DTOs.Story;

namespace JoyleeBook.StoryService.Api.Services.Interfaces;

public interface IStoryService
{
    Task<IReadOnlyList<ResponseStoryDTO>> GetAllStoriesAsync(CancellationToken cancellationToken);
    Task<ResponseStoryDTO?> GetStoryByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<ResponseStoryDTO> CreateStoryAsync(
        CreateStoryDTO story,
        CancellationToken cancellationToken);
    Task<ResponseStoryDTO?> UpdateStoryAsync(
        Guid id,
        UpdateStoryDTO story,
        CancellationToken cancellationToken);
    Task<bool> DeleteStoryAsync(Guid id, CancellationToken cancellationToken);
}
