namespace JoyleeBook.Community.Api.DTOs.Responses;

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
