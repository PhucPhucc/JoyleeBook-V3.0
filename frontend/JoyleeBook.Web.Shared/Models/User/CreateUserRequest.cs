namespace JoyleeBook.Web.Shared.Models.User;

public sealed record CreateUserRequest(
    string Username,
    string Password,
    string ConfirmPassword,
    string Role);
