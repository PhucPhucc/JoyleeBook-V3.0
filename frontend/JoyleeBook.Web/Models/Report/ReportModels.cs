namespace JoyleeBook.Web.Models.Report;

public enum ReportTargetType { Series = 0, Chapter = 1 }
public sealed record ContentReportResponse(Guid Id, string TargetType, Guid TargetId, Guid StoryId,
    Guid ReporterUserId, string Reason, string Status, DateTime CreatedAt,
    string TargetTitleSnapshot, Guid TargetAuthorIdSnapshot);
