using JoyleeBook.StoryService.Api.Entities;

namespace JoyleeBook.StoryService.Api.DTOs.Story;

public class ResponseStoryDTO
{
    public Guid Id { get; private set; }
    public Guid AuthorId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public string CoverImageUrl { get; private set; } = string.Empty;

    public StatusEnum Status { get; private set; }

    public bool IsPublish { get; private set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
