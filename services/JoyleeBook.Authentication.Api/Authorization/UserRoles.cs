namespace JoyleeBook.Authentication.Api.Authorization;

public static class UserRoles
{
    public const string Admin = "Admin";
    public const string Censor = "Censor";
    public const string Author = "Author";
    public const string Reader = "Reader";

    public static IReadOnlyList<string> All { get; } = [Admin, Censor, Author, Reader];

    public static string? Normalize(string? role) =>
        All.FirstOrDefault(knownRole => string.Equals(knownRole, role?.Trim(), StringComparison.OrdinalIgnoreCase));
}
