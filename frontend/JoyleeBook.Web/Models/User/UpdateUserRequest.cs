namespace JoyleeBook.Web.Models.User;

public sealed record UpdateUserRequest(
    string Username,
    string Role,
    string? Password,
    string? ConfirmPassword);
