using System.Text;
using Microsoft.AspNetCore.Identity;
using JoyleeBook.Authentication.Api.Constants;
using JoyleeBook.Authentication.Api.DTOs.Requests;
using JoyleeBook.Authentication.Api.DTOs.Responses;
using JoyleeBook.Authentication.Api.Entities;
using JoyleeBook.Authentication.Api.Repositories.Interfaces;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Services;

public sealed class AuthenticationService(
    IUserAccountRepository userAccounts,
    IPasswordHasher<UserAccount> passwordHasher,
    IRefreshTokenService refreshTokenService,
    IGoogleIdTokenValidator googleIdTokenValidator) : IAuthenticationService
{
    private const int MinUsernameLength = 3;
    private const int MaxUsernameLength = 64;
    private const int MaxUsernameAttempts = 20;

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
            ? await refreshTokenService.IssueAsync(account, cancellationToken)
            : null;
    }

    public async Task<SignInResponse?> SignInAsync(SignInRequest request, CancellationToken cancellationToken)
    {
        var normalizedUsername = request.Username.Trim().ToUpperInvariant();
        var account = await userAccounts.FindByNormalizedUsernameAsync(normalizedUsername, cancellationToken);

        if (account is null || !account.IsActive || string.IsNullOrEmpty(account.PasswordHash))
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

        return await refreshTokenService.IssueAsync(account, cancellationToken);
    }

    public async Task<SignInResponse?> SignInWithGoogleAsync(
        GoogleSignInRequest request,
        CancellationToken cancellationToken)
    {
        var identity = await googleIdTokenValidator.ValidateAsync(request.IdToken, cancellationToken);
        if (identity is null)
        {
            return null;
        }

        var account = await userAccounts.FindByGoogleSubjectAsync(identity.Subject, cancellationToken)
            ?? await CreateGoogleAccountAsync(identity, cancellationToken);

        return account is { IsActive: true }
            ? await refreshTokenService.IssueAsync(account, cancellationToken)
            : null;
    }

    private async Task<UserAccount?> CreateGoogleAccountAsync(
        GoogleIdentity identity,
        CancellationToken cancellationToken)
    {
        var baseUsername = CreateBaseUsername(identity.Email);
        for (var attempt = 0; attempt < MaxUsernameAttempts; attempt++)
        {
            var username = AppendSuffix(baseUsername, attempt);
            var normalizedUsername = username.ToUpperInvariant();
            if (await userAccounts.FindByNormalizedUsernameAsync(normalizedUsername, cancellationToken) is not null)
            {
                continue;
            }

            var account = new UserAccount
            {
                Id = Guid.NewGuid(),
                Username = username,
                NormalizedUsername = normalizedUsername,
                Email = identity.Email,
                GoogleSubject = identity.Subject,
                Role = UserRoles.Reader,
                IsActive = true,
                CreatedAtUtc = DateTimeOffset.UtcNow
            };

            if (await userAccounts.CreateAsync(account, cancellationToken))
            {
                return account;
            }

            // A concurrent request may have created the same Google account first.
            var existing = await userAccounts.FindByGoogleSubjectAsync(identity.Subject, cancellationToken);
            if (existing is not null)
            {
                return existing;
            }
        }

        return null;
    }

    private static string CreateBaseUsername(string email)
    {
        var localPart = email.Split('@', 2)[0];
        var builder = new StringBuilder(localPart.Length);
        foreach (var character in localPart)
        {
            if (char.IsAsciiLetterOrDigit(character) || character is '.' or '_' or '-')
            {
                builder.Append(character);
            }
        }

        var username = builder.ToString();
        if (username.Length < MinUsernameLength)
        {
            username = string.IsNullOrEmpty(username) ? "reader" : $"{username}_reader";
        }

        return username.Length > MaxUsernameLength ? username[..MaxUsernameLength] : username;
    }

    private static string AppendSuffix(string baseUsername, int attempt)
    {
        if (attempt == 0)
        {
            return baseUsername;
        }

        var suffix = attempt < MaxUsernameAttempts - 1
            ? attempt.ToString(System.Globalization.CultureInfo.InvariantCulture)
            : Guid.NewGuid().ToString("N")[..8];
        var prefixLength = Math.Min(baseUsername.Length, MaxUsernameLength - suffix.Length);
        return baseUsername[..prefixLength] + suffix;
    }
}
