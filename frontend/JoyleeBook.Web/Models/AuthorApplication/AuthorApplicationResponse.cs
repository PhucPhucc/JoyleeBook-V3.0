namespace JoyleeBook.Web.Models.AuthorApplication;

public sealed record AuthorApplicationResponse(
    Guid Id,
    Guid UserId,
    string Username,
    string? DisplayName,
    string? Message,
    string Status,
    string? ReviewNote,
    DateTimeOffset SubmittedAtUtc,
    DateTimeOffset? ReviewedAtUtc);
