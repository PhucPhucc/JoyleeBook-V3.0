namespace JoyleeBook.Web.Shared.Models.Profile;

/// <summary>Thông tin tài khoản do Authentication sở hữu (<c>GET /api/auth/me/account</c>).</summary>
public sealed record AccountResponse(
    DateTimeOffset CreatedAtUtc,
    string? AuthorTermsVersion,
    DateTimeOffset? AuthorTermsAcceptedAtUtc);
