namespace JoyleeBook.Web.Models.Report;

public enum ReportTargetType { Series = 0, Chapter = 1 }
public sealed record ContentReportResponse(Guid Id, string TargetType, Guid TargetId, Guid StoryId,
    Guid ReporterUserId, string Reason, string Status, DateTime CreatedAt,
    string TargetTitleSnapshot, Guid TargetAuthorIdSnapshot);

/// <summary>Snapshot đối tượng frontend đọc qua Gateway; <see cref="StoryId"/> là Series.Id.</summary>
public sealed record SubmitContentReportRequest(string Reason, Guid StoryId, string Title, Guid AuthorId);
