namespace JoyleeBook.Web.Shared.Models.User;

public sealed record UserResponse(
    Guid Id,
    string Username,
    string Role,
    bool IsActive,
    DateTimeOffset CreatedAtUtc);
