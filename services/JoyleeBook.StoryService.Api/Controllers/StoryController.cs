using JoyleeBook.StoryService.Api.DTOs.Story;
using JoyleeBook.StoryService.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace JoyleeBook.StoryService.Api.Controllers;

[Route("api/story")]
[ApiController]
public class StoryController : Controller
{
    private readonly IStoryService _storyService;

    public StoryController(IStoryService storyService)
    {
        _storyService = storyService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ResponseStoryDTO>>> Index()
    {
        var stories = await _storyService.GetAllTeachersAsync();
        return Ok(stories);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ResponseStoryDTO?>> Get(Guid id)
    {
        var story = await _storyService.GetTeacherByIdAsync(id);
        return Ok(story);
    }
}
