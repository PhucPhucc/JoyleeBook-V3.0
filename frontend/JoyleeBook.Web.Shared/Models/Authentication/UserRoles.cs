namespace JoyleeBook.Web.Shared.Models.Authentication;

public static class UserRoles
{
    public const string Admin = "Admin";
    public const string Censor = "Censor";
    public const string Author = "Author";
    public const string Reader = "Reader";

    public static bool IsKnown(string? role) => role is Admin or Censor or Author or Reader;
    public static bool CanManageSeries(string? role) => role is Admin or Author;
    public static bool CanManageUsers(string? role) => role is Admin;

    public static IReadOnlyList<string> All { get; } = [Admin, Censor, Author, Reader];
}
