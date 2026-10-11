namespace JoyleeBook.Web.Models.AuthorApplication;

public static class AuthorApplicationStatuses
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";

    public static IReadOnlyList<string> All { get; } = [Pending, Approved, Rejected];
}
