using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using JoyleeBook.Authentication.Api.Data;
using JoyleeBook.Authentication.Api.DTOs;
using JoyleeBook.Authentication.Api.Entities;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Services;

public sealed class AuthenticationService(
    AuthenticationDbContext database,
    IPasswordHasher<UserAccount> passwordHasher,
    IJwtTokenService jwtTokenService) : IAuthenticationService
{
    public async Task<SignInResponse?> SignInAsync(SignInRequest request, CancellationToken cancellationToken)
    {
        var normalizedUsername = request.Username.Trim().ToUpperInvariant();
        var account = await database.UserAccounts
            .SingleOrDefaultAsync(user => user.NormalizedUsername == normalizedUsername, cancellationToken);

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
            account.PasswordHash = passwordHasher.HashPassword(account, request.Password);
            await database.SaveChangesAsync(cancellationToken);
        }

        return jwtTokenService.CreateAccessToken(account);
    }
}
