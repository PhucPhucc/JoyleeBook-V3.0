using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.StoryService.Api.Entities;

public class Story
{
    public Guid Id { get; private set; }
    public Guid AuthorId { get; private set; }

    [MaxLength(200)]
    public string Title { get; private set; } = string.Empty;

    [MaxLength(1000)]
    public string Description { get; private set; } = string.Empty;

    [MaxLength(200)]
    public string CoverImageUrl { get; private set; } = string.Empty;

    public StatusEnum Status { get; private set; }

    public bool IsPublish { get; private set; }
    public bool IsDeleted { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
}

public enum StatusEnum
{
    Completed,
    Ongoing,
}
