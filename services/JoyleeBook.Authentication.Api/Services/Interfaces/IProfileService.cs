using JoyleeBook.Authentication.Api.DTOs.Requests;
using JoyleeBook.Authentication.Api.DTOs.Responses;

namespace JoyleeBook.Authentication.Api.Services.Interfaces;

public enum ChangePasswordError
{
    None,
    NotFound,
    InvalidCurrentPassword
}

public enum BecomeAuthorError
{
    None,
    NotFound,
    NotEligible,
    OutdatedTerms
}

public sealed record BecomeAuthorResult(SignInResponse? Token, BecomeAuthorError Error);

public interface IProfileService
{
    Task<ProfileResponse?> GetAsync(Guid userId, CancellationToken cancellationToken);

    Task<ProfileResponse?> UpdateAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken);

    Task<ChangePasswordError> ChangePasswordAsync(
        Guid userId,
        string currentJwtId,
        DateTimeOffset currentTokenExpiresAtUtc,
        ChangePasswordRequest request,
        CancellationToken cancellationToken);

    /// <summary>
    /// Nâng Reader thành Author khi chấp nhận điều khoản hiện hành, thu hồi token cũ và cấp token mới mang role Author.
    /// </summary>
    Task<BecomeAuthorResult> BecomeAuthorAsync(
        Guid userId,
        string currentJwtId,
        DateTimeOffset currentTokenExpiresAtUtc,
        BecomeAuthorRequest request,
        CancellationToken cancellationToken);
}
