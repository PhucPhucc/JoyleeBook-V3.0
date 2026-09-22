using JoyleeBook.StoryService.Api.DTOs.Story;
using JoyleeBook.StoryService.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace JoyleeBook.StoryService.Api.Controllers;

[Route("api/story")]
[ApiController]
public class StoryController : ControllerBase
{
    private readonly IStoryService _storyService;

    public StoryController(IStoryService storyService)
    {
        _storyService = storyService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ResponseStoryDTO>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ResponseStoryDTO>>> GetAll(
        CancellationToken cancellationToken)
    {
        var stories = await _storyService.GetAllStoriesAsync(cancellationToken);
        return Ok(stories);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ResponseStoryDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ResponseStoryDTO?>> Get(
        Guid id,
        CancellationToken cancellationToken)
    {
        var story = await _storyService.GetStoryByIdAsync(id, cancellationToken);
        return story is null ? NotFound() : Ok(story);
    }
}
