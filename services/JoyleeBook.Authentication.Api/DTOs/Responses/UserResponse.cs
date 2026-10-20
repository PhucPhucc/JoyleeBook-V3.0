namespace JoyleeBook.Authentication.Api.DTOs.Responses;

public sealed record UserResponse(
    Guid Id,
    string Username,
    string Role,
    bool IsActive,
    DateTimeOffset CreatedAtUtc);
