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

    public async Task<IReadOnlyList<ResponseStoryDTO>> GetAllStoriesAsync(
        CancellationToken cancellationToken)
    {
        var stories = await _storyRepository.GetAllStoriesAsync(cancellationToken);

        return _mapper.Map<IReadOnlyList<ResponseStoryDTO>>(stories);
    }

    public async Task<ResponseStoryDTO?> GetStoryByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var story = await _storyRepository.GetStoryByIdAsync(id, cancellationToken);

        return story is null ? null : _mapper.Map<ResponseStoryDTO>(story);
    }

    public Task<ResponseStoryDTO> CreateStoryAsync(
        CreateStoryDTO story,
        CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    public Task<ResponseStoryDTO?> UpdateStoryAsync(
        Guid id,
        UpdateStoryDTO story,
        CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    public Task<bool> DeleteStoryAsync(Guid id, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
}
