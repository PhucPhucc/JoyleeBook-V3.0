namespace JoyleeBook.Authentication.Api.DTOs.Responses;

// Settable properties keep the projection translatable when OData composes $filter/$orderby over it.
public sealed class UserQueryItem
{
    public Guid Id { get; init; }
    public string Username { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public DateTimeOffset CreatedAtUtc { get; init; }
}
