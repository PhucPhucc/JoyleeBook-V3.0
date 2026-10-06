namespace JoyleeBook.Library.Api.Entities;

public sealed class CompletedChapter
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid SeriesId { get; set; }
    public Guid ChapterId { get; set; }
    public int ChapterSortOrder { get; set; }
    public DateTime CompletedAt { get; set; }
}
