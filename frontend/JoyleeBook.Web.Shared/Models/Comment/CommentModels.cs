namespace JoyleeBook.Web.Shared.Models.Comment;

public sealed record CreateCommentRequest(Guid SeriesId, Guid ChapterId, string Content);

public sealed record UpdateCommentRequest(string Content);

public sealed record ReportCommentRequest(string Reason);

public sealed record CommentResponse(
    Guid Id,
    Guid SeriesId,
    Guid ChapterId,
    Guid UserId,
    string Username,
    string Content,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    bool IsEdited);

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
