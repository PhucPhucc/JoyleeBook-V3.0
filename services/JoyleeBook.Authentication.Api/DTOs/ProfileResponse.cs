namespace JoyleeBook.Authentication.Api.DTOs;

public sealed record ProfileResponse(
    Guid Id,
    string Username,
    string Role,
    string? DisplayName,
    string? Bio,
    string? AvatarUrl,
    string? Email,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc,
    DateTimeOffset? AuthorTermsAcceptedAtUtc);
