using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using JoyleeBook.Authentication.Api.Data;
using JoyleeBook.Authentication.Api.Entities;
using JoyleeBook.Authentication.Api.Repositories.Interfaces;

namespace JoyleeBook.Authentication.Api.Repositories;

public sealed class UserAccountRepository(AuthenticationDbContext database) : IUserAccountRepository
{
    public Task<UserAccount?> FindByNormalizedUsernameAsync(
        string normalizedUsername,
        CancellationToken cancellationToken) =>
        database.UserAccounts.SingleOrDefaultAsync(
            account => account.NormalizedUsername == normalizedUsername,
            cancellationToken);

    public async Task<bool> CreateAsync(
        UserAccount account,
        CancellationToken cancellationToken)
    {
        database.UserAccounts.Add(account);

        try
        {
            await database.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            database.Entry(account).State = EntityState.Detached;
            return false;
        }
    }

    public async Task UpdatePasswordHashAsync(
        UserAccount account,
        string passwordHash,
        CancellationToken cancellationToken)
    {
        account.PasswordHash = passwordHash;
        await database.SaveChangesAsync(cancellationToken);
    }
}
