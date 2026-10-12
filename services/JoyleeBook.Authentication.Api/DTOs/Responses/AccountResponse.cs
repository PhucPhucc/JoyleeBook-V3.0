namespace JoyleeBook.Authentication.Api.DTOs.Responses;

/// <summary>
/// Thông tin tài khoản của chính người gọi do Authentication sở hữu. Hồ sơ hiển thị thuộc User API.
/// </summary>
public sealed record AccountResponse(
    DateTimeOffset CreatedAtUtc,
    string? AuthorTermsVersion,
    DateTimeOffset? AuthorTermsAcceptedAtUtc);
