using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.SeriesService.Api.Entities;

public class Genre
{
    public Guid Id { get; set; }

    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation property liên kết nhiều- nhiều
    public ICollection<SeriesGenre> SeriesGenres { get; set; } = new List<SeriesGenre>();
}
