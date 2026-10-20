namespace JoyleeBook.Web.Shared.Models.Report;

public enum ReportTargetType { Series = 0, Chapter = 1 }

/// <summary>Handled*/ModeratorNote là null khi báo cáo còn chờ xử lý.</summary>
public sealed record ContentReportResponse(Guid Id, string TargetType, Guid TargetId, Guid StoryId,
    Guid ReporterUserId, string Reason, string Status, DateTime CreatedAt,
    string TargetTitleSnapshot, Guid TargetAuthorIdSnapshot,
    DateTime? HandledAt = null, Guid? HandledByUserId = null, string? ModeratorNote = null);

/// <summary>Snapshot đối tượng frontend đọc qua Gateway; <see cref="StoryId"/> là Series.Id.</summary>
public sealed record SubmitContentReportRequest(string Reason, Guid StoryId, string Title, Guid AuthorId);

/// <summary><see cref="Status"/> là <see cref="ReportStatuses.Resolved"/> hoặc <see cref="ReportStatuses.Dismissed"/>.</summary>
public sealed record UpdateContentReportStatusRequest(string Status, string? Note);

public static class ReportStatuses
{
    public const string Pending = "Pending";
    public const string Resolved = "Resolved";
    public const string Dismissed = "Dismissed";
}
