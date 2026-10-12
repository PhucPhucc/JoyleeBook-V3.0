using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using JoyleeBook.Authentication.Api.Constants;
using JoyleeBook.Authentication.Api.Entities;

namespace JoyleeBook.Authentication.Api.Data.Seeders;

public sealed class AdminAccountSeeder(
    AuthenticationDbContext database,
    IPasswordHasher<UserAccount> passwordHasher,
    IConfiguration configuration)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var username = configuration["AdminSeed:Username"];
        var password = configuration["AdminSeed:Password"];
        if (string.IsNullOrWhiteSpace(username) && string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("Configure both AdminSeed:Username and AdminSeed:Password, or leave both unset.");
        }

        username = username.Trim();
        if (username.Length > 64 || password.Length > 256)
        {
            throw new InvalidOperationException("AdminSeed username must be at most 64 characters and password at most 256 characters.");
        }

        var normalizedUsername = username.ToUpperInvariant();
        if (await database.UserAccounts.AnyAsync(
                account => account.NormalizedUsername == normalizedUsername,
                cancellationToken))
        {
            return;
        }

        var account = new UserAccount
        {
            Id = Guid.NewGuid(),
            Username = username,
            NormalizedUsername = normalizedUsername,
            Role = UserRoles.Admin,
            IsActive = true,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
        account.PasswordHash = passwordHasher.HashPassword(account, password);

        database.UserAccounts.Add(account);
        await database.SaveChangesAsync(cancellationToken);
    }
}
