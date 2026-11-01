using JoyleeBook.Authentication.Api.Constants;
using JoyleeBook.Authentication.Api.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.Authentication.Api.Data.Seeders;

public static class DemoDataSeeder
{
    // Mật khẩu chung của các tài khoản demo (chỉ seed ở Development).
    public const string Password = "DemoPassword123@";

    public static async Task SeedAsync(AuthenticationDbContext database, CancellationToken cancellationToken = default)
    {

        var samples = new[]
        {
            (Guid.Parse("d0000000-0000-4000-8000-000000000001"), "demo.reader", UserRoles.Reader, "reader@joyleebook.local"),
            // Shared fixture identity with Series demo data; no cross-database access.
            (Guid.Parse("d0000000-0000-4000-8000-000000000002"), "demo.author", UserRoles.Author, "author@joyleebook.local"),
            (Guid.Parse("d0000000-0000-4000-8000-000000000003"), "demo.admin", UserRoles.Admin, "admin@joyleebook.local"),
            (Guid.Parse("d0000000-0000-4000-8000-000000000004"), "tktoan", UserRoles.Reader, "tktoan10a1@gmail.com"),
            (Guid.Parse("d0000000-0000-4000-8000-000000000005"), "toantk", UserRoles.Reader, "toantk.ce190173@gmail.com"),
            (Guid.Parse("d0000000-0000-4000-8000-000000000006"), "demo.censor", UserRoles.Censor, "censor@joyleebook.local"),
            // Các author bổ sung, mỗi người sở hữu 3 Series mẫu bên Series API.
            (Guid.Parse("d0000000-0000-4000-8000-000000000007"), "demo.author2", UserRoles.Author, "author2@joyleebook.local"),
            (Guid.Parse("d0000000-0000-4000-8000-000000000008"), "demo.author3", UserRoles.Author, "author3@joyleebook.local"),
            (Guid.Parse("d0000000-0000-4000-8000-000000000009"), "demo.author4", UserRoles.Author, "author4@joyleebook.local")
        };
        var hasher = new PasswordHasher<UserAccount>();
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        foreach (var (id, username, role, email) in samples)
        {
            // Email là unique: không gán email demo nếu tài khoản khác (vd đăng nhập Google) đã dùng nó.
            var emailTaken = await database.UserAccounts.AnyAsync(
                account => account.Id != id && account.Email != null && account.Email.ToLower() == email, cancellationToken);
            var existing = await database.UserAccounts.FirstOrDefaultAsync(account => account.Id == id, cancellationToken);
            if (existing is not null)
            {
                if (existing.Email != email && !emailTaken)
                {
                    existing.Email = email;
                    await database.SaveChangesAsync(cancellationToken);
                }
                continue;
            }

            var normalized = username.ToUpperInvariant();
            if (await database.UserAccounts.AnyAsync(account => account.NormalizedUsername == normalized, cancellationToken))
                throw new InvalidOperationException("A demo username is already used by another account. Resolve the conflict or disable demo seeding.");

            var account = new UserAccount
            {
                Id = id,
                Username = username,
                NormalizedUsername = normalized,
                Email = emailTaken ? null : email,
                Role = role,
                IsActive = true,
                CreatedAtUtc = DateTimeOffset.UtcNow
            };
            account.PasswordHash = hasher.HashPassword(account, Password);
            database.UserAccounts.Add(account);
        }
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
