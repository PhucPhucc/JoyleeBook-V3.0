using JoyleeBook.Authentication.Api.DTOs;

namespace JoyleeBook.Authentication.Api.Services.Interfaces;

public enum ChangePasswordError
{
    None,
    NotFound,
    InvalidCurrentPassword
}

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
}
