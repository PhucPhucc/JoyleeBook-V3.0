namespace JoyleeBook.Web.Shared.Models.Profile;

public sealed record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword,
    string ConfirmNewPassword);
