namespace JoyleeBook.Library.Api.Entities;

public class Library
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid SeriesId { get; set; }
    public Guid ChapterId { get; set; }
    public int ChapterSortOrder { get; set; }
    public float ScrollPercentage { get; set; }
    public bool IsCompleted { get; set; }
    public DateTime LastReadAt { get; set; }
}