using Microsoft.AspNetCore.Identity;
using JoyleeBook.Authentication.Api.DTOs;
using JoyleeBook.Authentication.Api.Entities;
using JoyleeBook.Authentication.Api.Repositories.Interfaces;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Services;

public sealed class ProfileService(
    IUserAccountRepository userAccounts,
    IPasswordHasher<UserAccount> passwordHasher,
    ITokenRevocationService tokenRevocationService,
    TimeProvider timeProvider) : IProfileService
{
    public async Task<ProfileResponse?> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var account = await userAccounts.FindByIdAsync(userId, cancellationToken);
        return account is null ? null : ToResponse(account);
    }

    public async Task<ProfileResponse?> UpdateAsync(
        Guid userId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        var account = await userAccounts.FindByIdAsync(userId, cancellationToken);
        if (account is null)
        {
            return null;
        }

        account.DisplayName = Clean(request.DisplayName);
        account.Bio = Clean(request.Bio);
        account.AvatarUrl = Clean(request.AvatarUrl);
        account.Email = Clean(request.Email);
        account.UpdatedAtUtc = timeProvider.GetUtcNow();

        await userAccounts.UpdateAsync(account, cancellationToken);
        return ToResponse(account);
    }

    public async Task<ChangePasswordError> ChangePasswordAsync(
        Guid userId,
        string currentJwtId,
        DateTimeOffset currentTokenExpiresAtUtc,
        ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        var account = await userAccounts.FindByIdAsync(userId, cancellationToken);
        if (account is null)
        {
            return ChangePasswordError.NotFound;
        }

        var verification = passwordHasher.VerifyHashedPassword(account, account.PasswordHash, request.CurrentPassword);
        if (verification == PasswordVerificationResult.Failed)
        {
            return ChangePasswordError.InvalidCurrentPassword;
        }

        account.UpdatedAtUtc = timeProvider.GetUtcNow();
        await userAccounts.UpdatePasswordHashAsync(
            account,
            passwordHasher.HashPassword(account, request.NewPassword),
            cancellationToken);

        // The caller must sign in again with the new password.
        await tokenRevocationService.RevokeAsync(userId, currentJwtId, currentTokenExpiresAtUtc, cancellationToken);
        return ChangePasswordError.None;
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static ProfileResponse ToResponse(UserAccount account) => new(
        account.Id,
        account.Username,
        account.Role,
        account.DisplayName,
        account.Bio,
        account.AvatarUrl,
        account.Email,
        account.CreatedAtUtc,
        account.UpdatedAtUtc);
}
