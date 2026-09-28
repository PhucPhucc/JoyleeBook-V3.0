using Microsoft.AspNetCore.Identity;
using JoyleeBook.Authentication.Api.Authorization;
using JoyleeBook.Authentication.Api.DTOs;
using JoyleeBook.Authentication.Api.Entities;
using JoyleeBook.Authentication.Api.Repositories.Interfaces;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Services;

public sealed class AuthenticationService(
    IUserAccountRepository userAccounts,
    IPasswordHasher<UserAccount> passwordHasher,
    IJwtTokenService jwtTokenService) : IAuthenticationService
{
    public async Task<SignInResponse?> SignUpAsync(
        SignUpRequest request,
        CancellationToken cancellationToken)
    {
        var username = request.Username.Trim();
        var normalizedUsername = username.ToUpperInvariant();
        if (await userAccounts.FindByNormalizedUsernameAsync(normalizedUsername, cancellationToken) is not null)
        {
            return null;
        }

        var account = new UserAccount
        {
            Id = Guid.NewGuid(),
            Username = username,
            NormalizedUsername = normalizedUsername,
            Role = UserRoles.Reader,
            IsActive = true,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
        account.PasswordHash = passwordHasher.HashPassword(account, request.Password);

        return await userAccounts.CreateAsync(account, cancellationToken)
            ? jwtTokenService.CreateAccessToken(account)
            : null;
    }

    public async Task<SignInResponse?> SignInAsync(SignInRequest request, CancellationToken cancellationToken)
    {
        var normalizedUsername = request.Username.Trim().ToUpperInvariant();
        var account = await userAccounts.FindByNormalizedUsernameAsync(normalizedUsername, cancellationToken);

        if (account is null || !account.IsActive)
        {
            return null;
        }

        var verification = passwordHasher.VerifyHashedPassword(account, account.PasswordHash, request.Password);
        if (verification == PasswordVerificationResult.Failed)
        {
            return null;
        }

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            await userAccounts.UpdatePasswordHashAsync(
                account,
                passwordHasher.HashPassword(account, request.Password),
                cancellationToken);
        }

        return jwtTokenService.CreateAccessToken(account);
    }
}
