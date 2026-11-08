namespace JoyleeBook.Community.Api.DTOs.Responses;

public sealed record CommentReportResponse(
    Guid Id,
    Guid CommentId,
    Guid ChapterId,
    Guid ReporterUserId,
    string Reason,
    string Status,
    DateTime CreatedAt,
    Guid CommentAuthorId,
    string CommentAuthorUsername,
    string CommentContent,
    DateTime? HandledAt = null,
    Guid? HandledByUserId = null,
    string? ModeratorNote = null);
