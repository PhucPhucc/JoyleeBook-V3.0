using JoyleeBook.Authentication.Api.Constants;
using JoyleeBook.Authentication.Api.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.Authentication.Api.Data.Seeders;

public static class DemoDataSeeder
{
    public static async Task SeedAsync(AuthenticationDbContext database, IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        if (!configuration.GetValue<bool>("DemoSeed:Enabled")) return;

        var password = configuration["DemoSeed:Password"];
        if (string.IsNullOrWhiteSpace(password) || password.Length < 12 || password.Length > 256)
            throw new InvalidOperationException("Set DEMO_SEED_PASSWORD to 12-256 characters, or disable DEMO_SEED_ENABLED.");

        var samples = new[]
        {
            (Guid.Parse("d0000000-0000-4000-8000-000000000001"), "demo.reader", UserRoles.Reader),
            // Shared fixture identity with Series demo data; no cross-database access.
            (Guid.Parse("d0000000-0000-4000-8000-000000000002"), "demo.author", UserRoles.Author),
            (Guid.Parse("d0000000-0000-4000-8000-000000000003"), "demo.admin", UserRoles.Admin)
        };
        var hasher = new PasswordHasher<UserAccount>();
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        foreach (var (id, username, role) in samples)
        {
            if (await database.UserAccounts.AnyAsync(account => account.Id == id, cancellationToken)) continue;
            var normalized = username.ToUpperInvariant();
            if (await database.UserAccounts.AnyAsync(account => account.NormalizedUsername == normalized, cancellationToken))
                throw new InvalidOperationException("A demo username is already used by another account. Resolve the conflict or disable demo seeding.");

            var account = new UserAccount
            {
                Id = id, Username = username, NormalizedUsername = normalized,
                Role = role, IsActive = true, CreatedAtUtc = DateTimeOffset.UtcNow
            };
            account.PasswordHash = hasher.HashPassword(account, password);
            database.UserAccounts.Add(account);
        }
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
