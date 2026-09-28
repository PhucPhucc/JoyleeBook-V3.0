using System.ComponentModel.DataAnnotations;
namespace JoyleeBook.Chapters.Api.Entities;

public class Chapters
{
    public Guid Id { get; set; }
    public Guid SeriesId { get; set; }
    public int Order { get; set; }

    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(5000)]
    public string Content { get; set; } = string.Empty;

    public ChapterStatus Status { get; set; }

    public DateTime IsPublish { get; set; }
    public DateTime IsDeleted { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public enum ChapterStatus
{
    Draft,
    Pending,
    Published
}
