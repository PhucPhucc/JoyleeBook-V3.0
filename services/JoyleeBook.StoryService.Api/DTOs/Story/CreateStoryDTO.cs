namespace JoyleeBook.StoryService.Api.DTOs.Story;

using System.ComponentModel.DataAnnotations;

public class CreateStoryDTO
{
    [Required]
    public Guid AuthorId { get; set; }

    [Required]
    [StringLength(200, MinimumLength = 1)]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    [StringLength(200)]
    [Url]
    public string CoverImageUrl { get; set; } = string.Empty;
}
