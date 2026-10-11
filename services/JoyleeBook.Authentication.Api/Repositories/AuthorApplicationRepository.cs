using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using JoyleeBook.Authentication.Api.Authorization;
using JoyleeBook.Authentication.Api.Data;
using JoyleeBook.Authentication.Api.Entities;
using JoyleeBook.Authentication.Api.Repositories.Interfaces;

namespace JoyleeBook.Authentication.Api.Repositories;

public sealed class AuthorApplicationRepository(AuthenticationDbContext database) : IAuthorApplicationRepository
{
    public Task<AuthorApplication?> FindLatestByUserAsync(Guid userAccountId, CancellationToken cancellationToken) =>
        database.AuthorApplications
            .AsNoTracking()
            .Include(application => application.UserAccount)
            .Where(application => application.UserAccountId == userAccountId)
            .OrderByDescending(application => application.SubmittedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<AuthorApplication>> GetAllAsync(string? status, CancellationToken cancellationToken)
    {
        var query = database.AuthorApplications
            .AsNoTracking()
            .Include(application => application.UserAccount)
            .AsQueryable();

        if (status is not null)
        {
            query = query.Where(application => application.Status == status);
        }

        // Pending applications are reviewed first-come, first-served; decided ones show the newest first.
        query = status == AuthorApplicationStatuses.Pending
            ? query.OrderBy(application => application.SubmittedAtUtc)
            : query.OrderByDescending(application => application.SubmittedAtUtc);

        return await query.ToListAsync(cancellationToken);
    }

    public Task<int> CountByStatusAsync(string status, CancellationToken cancellationToken) =>
        database.AuthorApplications.CountAsync(application => application.Status == status, cancellationToken);

    public Task<AuthorApplication?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        database.AuthorApplications
            .Include(application => application.UserAccount)
            .SingleOrDefaultAsync(application => application.Id == id, cancellationToken);

    public async Task<bool> CreateAsync(AuthorApplication application, CancellationToken cancellationToken)
    {
        database.AuthorApplications.Add(application);

        try
        {
            await database.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            database.Entry(application).State = EntityState.Detached;
            return false;
        }
    }

    public async Task<bool> SaveReviewAsync(AuthorApplication application, CancellationToken cancellationToken)
    {
        try
        {
            await database.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }
}
