namespace JoyleeBook.Web.Shared.Models.User;

public sealed record UpdateUserRequest(
    string Username,
    string Role,
    string? Password,
    string? ConfirmPassword);
