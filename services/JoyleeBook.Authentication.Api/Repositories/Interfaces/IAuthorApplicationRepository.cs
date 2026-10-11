using JoyleeBook.Authentication.Api.Entities;

namespace JoyleeBook.Authentication.Api.Repositories.Interfaces;

public interface IAuthorApplicationRepository
{
    Task<AuthorApplication?> FindLatestByUserAsync(Guid userAccountId, CancellationToken cancellationToken);

    Task<IReadOnlyList<AuthorApplication>> GetAllAsync(string? status, CancellationToken cancellationToken);

    Task<int> CountByStatusAsync(string status, CancellationToken cancellationToken);

    Task<AuthorApplication?> FindByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> CreateAsync(AuthorApplication application, CancellationToken cancellationToken);

    /// <summary>
    /// Saves a review decision together with any change to the applicant account.
    /// Returns false when another reviewer already decided the application.
    /// </summary>
    Task<bool> SaveReviewAsync(AuthorApplication application, CancellationToken cancellationToken);
}
