using JoyleeBook.UserService.Api.Data;
using JoyleeBook.UserService.Api.Entities;
using JoyleeBook.UserService.Api.Repositories.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace JoyleeBook.UserService.Api.Repositories;

public sealed class UserProfileRepository : IUserProfileRepository
{
    private readonly UserDbContext _database;

    public UserProfileRepository(UserDbContext database)
    {
        _database = database;
    }
    public Task<UserProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken) =>
        _database.UserProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

    public async Task<bool> TryAddAsync(UserProfile profile, CancellationToken cancellationToken)
    {
        _database.UserProfiles.Add(profile);
        try
        {
            await _database.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            _database.Entry(profile).State = EntityState.Detached;
            return false;
        }
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        _database.SaveChangesAsync(cancellationToken);
}
