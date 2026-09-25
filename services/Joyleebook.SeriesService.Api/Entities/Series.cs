using System.ComponentModel.DataAnnotations;

namespace Joyleebook.SeriesService.Api.Entities;

public class Series
{
    public Guid Id { get; set; }
    public Guid AuthorId { get; set; }

    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(200)]
    public string CoverImageUrl { get; set; } = string.Empty;

    public StatusEnum Status { get; set; }

    public bool IsPublish { get; set; }
    public bool IsDeleted { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public enum StatusEnum
{
    Completed,
    Ongoing,
}
