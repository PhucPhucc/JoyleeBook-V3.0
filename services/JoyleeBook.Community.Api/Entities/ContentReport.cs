namespace JoyleeBook.Community.Api.Entities;

public enum ReportTargetType { Series = 0, Chapter = 1 }
public enum ContentReportStatus { Pending = 0, Resolved = 1, Dismissed = 2 }

public sealed class ContentReport
{
    public Guid Id { get; set; }
    public ReportTargetType TargetType { get; set; }
    public Guid TargetId { get; set; }
    public Guid StoryId { get; set; }
    public Guid ReporterUserId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public ContentReportStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public string TargetTitleSnapshot { get; set; } = string.Empty;
    public Guid TargetAuthorIdSnapshot { get; set; }

    // Kết quả kiểm duyệt; null khi báo cáo còn Pending.
    public DateTime? HandledAt { get; set; }
    public Guid? HandledByUserId { get; set; }
    public string? ModeratorNote { get; set; }
}
