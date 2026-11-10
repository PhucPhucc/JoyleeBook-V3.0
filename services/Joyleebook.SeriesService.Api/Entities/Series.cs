using System.ComponentModel.DataAnnotations;
using JoyleeBook.SeriesService.Api.Entities;

namespace Joyleebook.SeriesService.Api.Entities;

public class Series
{
    public Guid Id { get; set; }
    public Guid AuthorId { get; set; }

    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(500)]
    public string CoverImageUrl { get; set; } = string.Empty;

    public StatusEnum Status { get; set; }

    public bool IsPublish { get; set; }
    public bool IsDeleted { get; set; }
    public bool IsLocked { get; set; }
    [MaxLength(500)]
    public string? LockedReason { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation property
    public ICollection<SeriesGenre> SeriesGenres { get; set; } = new List<SeriesGenre>();

    public IEnumerable<Genre> Genres => SeriesGenres
        .Where(sg => sg.Genre != null && !sg.Genre.IsDeleted)
        .Select(sg => sg.Genre);
}

public enum StatusEnum
{
    Completed,
    Ongoing,
}
