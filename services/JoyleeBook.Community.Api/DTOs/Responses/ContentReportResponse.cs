namespace JoyleeBook.Community.Api.DTOs.Responses;

/// <summary>Các trường Handled*/ModeratorNote là null khi báo cáo còn chờ xử lý.</summary>
public sealed record ContentReportResponse(
    Guid Id, string TargetType, Guid TargetId, Guid StoryId,
    Guid ReporterUserId, string Reason, string Status, DateTime CreatedAt,
    string TargetTitleSnapshot, Guid TargetAuthorIdSnapshot,
    DateTime? HandledAt, Guid? HandledByUserId, string? ModeratorNote);
