namespace JoyleeBook.Authentication.Api.Authorization;

public static class AuthorApplicationStatuses
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";

    public static IReadOnlyList<string> All { get; } = [Pending, Approved, Rejected];

    public static string? Normalize(string? status) =>
        All.FirstOrDefault(knownStatus => string.Equals(knownStatus, status?.Trim(), StringComparison.OrdinalIgnoreCase));
}
