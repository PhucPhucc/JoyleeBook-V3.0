namespace JoyleeBook.Community.Api.DTOs.Responses;

public sealed record ContentReportResponse(
    Guid Id, string TargetType, Guid TargetId, Guid StoryId,
    Guid ReporterUserId, string Reason, string Status, DateTime CreatedAt,
    string TargetTitleSnapshot, Guid TargetAuthorIdSnapshot);
