using JoyleeBook.StoryService.Api.Entities;

namespace JoyleeBook.StoryService.Api.DTOs.Story;

public class ResponseStoryDTO
{
    public Guid Id { get; init; }
    public Guid AuthorId { get; init; }

    public string Title { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public string CoverImageUrl { get; init; } = string.Empty;

    public StatusEnum Status { get; init; }

    public bool IsPublish { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }
}
