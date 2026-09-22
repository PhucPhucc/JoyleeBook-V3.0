using JoyleeBook.StoryService.Api.DTOs.Story;

namespace JoyleeBook.StoryService.Api.Services.Interfaces;

public interface IStoryService
{
    Task<IEnumerable<ResponseStoryDTO>> GetAllTeachersAsync();
    Task<ResponseStoryDTO?> GetTeacherByIdAsync(Guid id);
    Task<ResponseStoryDTO> CreateTeacherAsync(CreateStoryDTO teacher);
    Task<ResponseStoryDTO?> UpdateTeacherAsync(Guid id, UpdateStoryDTO teacher);
    Task<bool> DeleteTeacherAsync(Guid? id);
}
