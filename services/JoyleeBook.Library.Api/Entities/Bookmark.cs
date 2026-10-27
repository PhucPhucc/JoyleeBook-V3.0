namespace JoyleeBook.Library.Api.Entities;

public class Bookmark
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid SeriesId { get; set; }
    public DateTime CreatedAt { get; set; }
}
