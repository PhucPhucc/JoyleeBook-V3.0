namespace JoyleeBook.Community.Api.Entities;

public class CommentReport
{
    public Guid Id { get; set; }

    public Guid CommentId { get; set; }

    public Guid ReporterUserId { get; set; }

    public string Reason { get; set; } = string.Empty;

    public CommentReportStatus Status { get; set; }

    public DateTime CreatedAt { get; set; }

    public Comment Comment { get; set; } = null!;
}
