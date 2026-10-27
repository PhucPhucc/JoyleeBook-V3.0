namespace JoyleeBook.Chapters.Api.Entities;

public class Chapter
{
    public Guid Id { get; set; }
    public Guid SeriesId { get; set; }
    public Guid AuthorId { get; set; }
    public int SortOrder { get; set; }
    public string Title { get; set; } = String.Empty;
    public string Content { get; set; } = String.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
    public DateTime? PublishedAt { get; set; }
    public ChapterStatus Status { get; set; } = ChapterStatus.Pending;
    public string? RejectionReason { get; set; }
    public Guid? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }
}