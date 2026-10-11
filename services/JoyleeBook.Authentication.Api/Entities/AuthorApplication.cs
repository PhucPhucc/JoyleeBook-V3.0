using JoyleeBook.Authentication.Api.Authorization;

namespace JoyleeBook.Authentication.Api.Entities;

public sealed class AuthorApplication
{
    public Guid Id { get; set; }
    public Guid UserAccountId { get; set; }
    public string? Message { get; set; }
    public string Status { get; set; } = AuthorApplicationStatuses.Pending;
    public string? ReviewNote { get; set; }
    public Guid? ReviewedByUserId { get; set; }
    public DateTimeOffset SubmittedAtUtc { get; set; }
    public DateTimeOffset? ReviewedAtUtc { get; set; }
    public UserAccount UserAccount { get; set; } = null!;
}
