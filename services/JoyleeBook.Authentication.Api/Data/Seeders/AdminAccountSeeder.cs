using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using JoyleeBook.Authentication.Api.Constants;
using JoyleeBook.Authentication.Api.Entities;

namespace JoyleeBook.Authentication.Api.Data.Seeders;

public sealed class AdminAccountSeeder
{
    private readonly AuthenticationDbContext _database;
    private readonly IPasswordHasher<UserAccount> _passwordHasher;
    private readonly IConfiguration _configuration;

    public AdminAccountSeeder(
        AuthenticationDbContext database,
        IPasswordHasher<UserAccount> passwordHasher,
        IConfiguration configuration)
    {
        _database = database;
        _passwordHasher = passwordHasher;
        _configuration = configuration;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var username = _configuration["AdminSeed:Username"];
        var password = _configuration["AdminSeed:Password"];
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
        if (await _database.UserAccounts.AnyAsync(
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
        account.PasswordHash = _passwordHasher.HashPassword(account, password);

        _database.UserAccounts.Add(account);
        await _database.SaveChangesAsync(cancellationToken);
    }
}
