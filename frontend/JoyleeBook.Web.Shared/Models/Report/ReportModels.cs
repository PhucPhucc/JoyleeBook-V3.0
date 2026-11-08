namespace JoyleeBook.Web.Shared.Models.Report;

public enum ReportTargetType { Series = 0, Chapter = 1 }

/// <summary>Handled*/ModeratorNote là null khi báo cáo còn chờ xử lý.</summary>
public sealed record ContentReportResponse(Guid Id, string TargetType, Guid TargetId, Guid StoryId,
    Guid ReporterUserId, string Reason, string Status, DateTime CreatedAt,
    string TargetTitleSnapshot, Guid TargetAuthorIdSnapshot,
    DateTime? HandledAt = null, Guid? HandledByUserId = null, string? ModeratorNote = null);

/// <summary>Community tự lấy tiêu đề/tác giả từ Series/Chapters nên chỉ cần lý do.</summary>
public sealed record SubmitContentReportRequest(string Reason);

/// <summary><see cref="Status"/> là <see cref="ReportStatuses.Resolved"/> hoặc <see cref="ReportStatuses.Dismissed"/>.</summary>
public sealed record UpdateContentReportStatusRequest(string Status, string? Note);

/// <summary>Cùng contract trạng thái/ghi chú nhưng dành cho báo cáo bình luận.</summary>
public sealed record UpdateCommentReportStatusRequest(string Status, string? Note);

public static class ReportStatuses
{
    public const string Pending = "Pending";
    public const string Resolved = "Resolved";
    public const string Dismissed = "Dismissed";
}
