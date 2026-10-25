using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using JoyleeBook.Authentication.Api.Constants;
using JoyleeBook.Authentication.Api.Data;
using JoyleeBook.Authentication.Api.Entities;
using JoyleeBook.Authentication.Api.Repositories.Interfaces;

namespace JoyleeBook.Authentication.Api.Repositories;

public sealed class UserAccountRepository : IUserAccountRepository
{
    private readonly AuthenticationDbContext _database;

    public UserAccountRepository(AuthenticationDbContext database)
    {
        _database = database;
    }

    public async Task<IReadOnlyList<UserAccount>> GetAllAsync(CancellationToken cancellationToken) =>
        await _database.UserAccounts
            .AsNoTracking()
            .OrderBy(account => account.Username)
            .ToListAsync(cancellationToken);

    public IQueryable<UserAccount> Query() => _database.UserAccounts.AsNoTracking();

    // Một truy vấn đếm cả bốn chỉ số cho thẻ tổng quan của trang quản trị.
    public async Task<UserAccountStats> GetStatsAsync(CancellationToken cancellationToken) =>
        await _database.UserAccounts
            .GroupBy(_ => 1)
            .Select(accounts => new UserAccountStats(
                accounts.Count(),
                accounts.Count(account => account.IsActive),
                accounts.Count(account => !account.IsActive),
                accounts.Count(account => account.Role == UserRoles.Admin)))
            .SingleOrDefaultAsync(cancellationToken)
        ?? new UserAccountStats(0, 0, 0, 0);

    public async Task<UserAccountSystemStats> GetSystemStatisticsAsync(DateTimeOffset? fromDate, CancellationToken cancellationToken)
    {
        var stats = await _database.UserAccounts
            .GroupBy(_ => 1)
            .Select(accounts => new UserAccountSystemStats(
                accounts.Count(),
                accounts.Count(a => a.IsActive),
                accounts.Count(a => !a.IsActive),
                accounts.Count(a => a.Role == UserRoles.Admin),
                accounts.Count(a => a.Role == UserRoles.Censor),
                accounts.Count(a => a.Role == UserRoles.Author),
                accounts.Count(a => a.Role == UserRoles.Reader),
                fromDate.HasValue ? accounts.Count(a => a.CreatedAtUtc >= fromDate.Value) : accounts.Count()
            ))
            .SingleOrDefaultAsync(cancellationToken);

        return stats ?? new UserAccountSystemStats(0, 0, 0, 0, 0, 0, 0, 0);
    }

    public Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _database.UserAccounts.SingleOrDefaultAsync(account => account.Id == id, cancellationToken);

    public async Task<IReadOnlyList<UserAccount>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken) =>
        await _database.UserAccounts
            .AsNoTracking()
            .Where(account => ids.Contains(account.Id))
            .ToListAsync(cancellationToken);

    public Task<UserAccount?> FindByNormalizedUsernameAsync(
        string normalizedUsername,
        CancellationToken cancellationToken) =>
        _database.UserAccounts.SingleOrDefaultAsync(
            account => account.NormalizedUsername == normalizedUsername,
            cancellationToken);

    public Task<UserAccount?> FindByGoogleSubjectAsync(
        string googleSubject,
        CancellationToken cancellationToken) =>
        _database.UserAccounts.SingleOrDefaultAsync(
            account => account.GoogleSubject == googleSubject,
            cancellationToken);

    public Task<bool> IsEmailTakenAsync(
        string email,
        Guid? excludeUserId,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        return _database.UserAccounts.AnyAsync(
            account => account.Email != null
                && account.Email.ToLower() == normalizedEmail
                && (excludeUserId == null || account.Id != excludeUserId),
            cancellationToken);
    }

    public async Task<bool> CreateAsync(
        UserAccount account,
        CancellationToken cancellationToken)
    {
        _database.UserAccounts.Add(account);

        try
        {
            await _database.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            _database.Entry(account).State = EntityState.Detached;
            return false;
        }
    }

    public async Task UpdatePasswordHashAsync(
        UserAccount account,
        string passwordHash,
        CancellationToken cancellationToken)
    {
        account.PasswordHash = passwordHash;
        await _database.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(UserAccount account, CancellationToken cancellationToken)
    {
        try
        {
            await _database.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            _database.Entry(account).State = EntityState.Unchanged;
            return false;
        }
    }

    public async Task DeleteAsync(UserAccount account, CancellationToken cancellationToken)
    {
        _database.UserAccounts.Remove(account);
        await _database.SaveChangesAsync(cancellationToken);
    }
}
