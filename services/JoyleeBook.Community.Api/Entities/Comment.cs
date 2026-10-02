namespace JoyleeBook.Community.Api.Entities;

public class Comment
{
    public Guid Id { get; set; }

    public Guid SeriesId { get; set; }

    public Guid ChapterId { get; set; }

    public Guid UserId { get; set; }

    public string Username { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public ICollection<CommentReport> Reports { get; set; } = [];
}
