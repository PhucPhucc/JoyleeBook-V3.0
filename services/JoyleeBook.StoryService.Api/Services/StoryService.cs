using AutoMapper;
using JoyleeBook.StoryService.Api.DTOs.Story;
using JoyleeBook.StoryService.Api.Repository;
using JoyleeBook.StoryService.Api.Services.Interfaces;

namespace JoyleeBook.StoryService.Api.Services;

public class StoryService : IStoryService
{
    private readonly IStoryRepository _storyRepository;
    private readonly IMapper _mapper;

    public StoryService(IStoryRepository storyRepository, IMapper mapper)
    {
        _storyRepository = storyRepository;
        _mapper = mapper;
    }

    public async Task<IEnumerable<ResponseStoryDTO>> GetAllTeachersAsync()
    {
        var stories = await _storyRepository.GetAllStoriesAsync();

        return _mapper.Map<IEnumerable<ResponseStoryDTO>>(stories);
    }

    public async Task<ResponseStoryDTO?> GetTeacherByIdAsync(Guid id)
    {
        var story = await _storyRepository.GetStoryByIdAsync(id);

        return _mapper.Map<ResponseStoryDTO>(story);
    }

    public Task<ResponseStoryDTO> CreateTeacherAsync(CreateStoryDTO teacher)
    {
        throw new NotImplementedException();
    }

    public Task<ResponseStoryDTO?> UpdateTeacherAsync(Guid id, UpdateStoryDTO teacher)
    {
        throw new NotImplementedException();
    }

    public Task<bool> DeleteTeacherAsync(Guid? id)
    {
        throw new NotImplementedException();
    }
}
