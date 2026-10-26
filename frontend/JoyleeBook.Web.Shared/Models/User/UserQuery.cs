namespace JoyleeBook.Web.Shared.Models.User;

public sealed record UserQuery
{
    public string? Search { get; init; }
    public string? Role { get; init; }
    public bool? IsActive { get; init; }
    public string? OrderBy { get; init; }
    public bool Descending { get; init; }
    public int Skip { get; init; }
    public int Top { get; init; } = 10;
}
