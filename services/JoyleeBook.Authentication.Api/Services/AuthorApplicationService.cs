using JoyleeBook.Authentication.Api.Authorization;
using JoyleeBook.Authentication.Api.DTOs;
using JoyleeBook.Authentication.Api.Entities;
using JoyleeBook.Authentication.Api.Repositories.Interfaces;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Services;

public sealed class AuthorApplicationService(
    IAuthorApplicationRepository applications,
    IUserAccountRepository userAccounts,
    TimeProvider timeProvider) : IAuthorApplicationService
{
    public async Task<AuthorApplicationResponse?> GetMineAsync(Guid userId, CancellationToken cancellationToken)
    {
        var application = await applications.FindLatestByUserAsync(userId, cancellationToken);
        return application is null ? null : ToResponse(application);
    }

    public async Task<AuthorApplicationResult<AuthorApplicationResponse>> SubmitAsync(
        Guid userId,
        SubmitAuthorApplicationRequest request,
        CancellationToken cancellationToken)
    {
        var account = await userAccounts.FindByIdAsync(userId, cancellationToken);
        if (account is null)
        {
            return AuthorApplicationResult<AuthorApplicationResponse>.Failure(AuthorApplicationError.NotFound);
        }

        if (!IsEligible(account))
        {
            return AuthorApplicationResult<AuthorApplicationResponse>.Failure(AuthorApplicationError.NotEligible);
        }

        var latest = await applications.FindLatestByUserAsync(userId, cancellationToken);
        if (latest?.Status == AuthorApplicationStatuses.Pending)
        {
            return AuthorApplicationResult<AuthorApplicationResponse>.Failure(AuthorApplicationError.AlreadyPending);
        }

        var application = new AuthorApplication
        {
            Id = Guid.NewGuid(),
            UserAccountId = account.Id,
            UserAccount = account,
            Message = string.IsNullOrWhiteSpace(request.Message) ? null : request.Message.Trim(),
            Status = AuthorApplicationStatuses.Pending,
            SubmittedAtUtc = timeProvider.GetUtcNow()
        };

        // The filtered unique index rejects a second pending application submitted concurrently.
        return await applications.CreateAsync(application, cancellationToken)
            ? AuthorApplicationResult<AuthorApplicationResponse>.Success(ToResponse(application))
            : AuthorApplicationResult<AuthorApplicationResponse>.Failure(AuthorApplicationError.AlreadyPending);
    }

    public async Task<AuthorApplicationResult<IReadOnlyList<AuthorApplicationResponse>>> ListAsync(
        string? status,
        CancellationToken cancellationToken)
    {
        string? normalizedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            normalizedStatus = AuthorApplicationStatuses.Normalize(status);
            if (normalizedStatus is null)
            {
                return AuthorApplicationResult<IReadOnlyList<AuthorApplicationResponse>>.Failure(
                    AuthorApplicationError.InvalidStatus);
            }
        }

        var items = await applications.GetAllAsync(normalizedStatus, cancellationToken);
        return AuthorApplicationResult<IReadOnlyList<AuthorApplicationResponse>>.Success(
            items.Select(ToResponse).ToList());
    }

    public Task<int> CountPendingAsync(CancellationToken cancellationToken) =>
        applications.CountByStatusAsync(AuthorApplicationStatuses.Pending, cancellationToken);

    public Task<AuthorApplicationResult<AuthorApplicationResponse>> ApproveAsync(
        Guid id,
        Guid reviewerId,
        ReviewAuthorApplicationRequest request,
        CancellationToken cancellationToken) =>
        ReviewAsync(id, reviewerId, request, approve: true, cancellationToken);

    public Task<AuthorApplicationResult<AuthorApplicationResponse>> RejectAsync(
        Guid id,
        Guid reviewerId,
        ReviewAuthorApplicationRequest request,
        CancellationToken cancellationToken) =>
        ReviewAsync(id, reviewerId, request, approve: false, cancellationToken);

    private async Task<AuthorApplicationResult<AuthorApplicationResponse>> ReviewAsync(
        Guid id,
        Guid reviewerId,
        ReviewAuthorApplicationRequest request,
        bool approve,
        CancellationToken cancellationToken)
    {
        var application = await applications.FindByIdAsync(id, cancellationToken);
        if (application is null)
        {
            return AuthorApplicationResult<AuthorApplicationResponse>.Failure(AuthorApplicationError.NotFound);
        }

        if (application.Status != AuthorApplicationStatuses.Pending)
        {
            return AuthorApplicationResult<AuthorApplicationResponse>.Failure(AuthorApplicationError.AlreadyReviewed);
        }

        if (approve)
        {
            // The account may have been banned or had its role changed since it applied.
            if (!IsEligible(application.UserAccount))
            {
                return AuthorApplicationResult<AuthorApplicationResponse>.Failure(AuthorApplicationError.NotEligible);
            }

            application.UserAccount.Role = UserRoles.Author;
        }

        application.Status = approve ? AuthorApplicationStatuses.Approved : AuthorApplicationStatuses.Rejected;
        application.ReviewNote = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        application.ReviewedByUserId = reviewerId;
        application.ReviewedAtUtc = timeProvider.GetUtcNow();

        // The application and the role change are saved in the same SaveChanges transaction.
        return await applications.SaveReviewAsync(application, cancellationToken)
            ? AuthorApplicationResult<AuthorApplicationResponse>.Success(ToResponse(application))
            : AuthorApplicationResult<AuthorApplicationResponse>.Failure(AuthorApplicationError.AlreadyReviewed);
    }

    private static bool IsEligible(UserAccount account) =>
        account.IsActive && account.Role == UserRoles.Reader;

    private static AuthorApplicationResponse ToResponse(AuthorApplication application) => new(
        application.Id,
        application.UserAccountId,
        application.UserAccount.Username,
        application.UserAccount.DisplayName,
        application.Message,
        application.Status,
        application.ReviewNote,
        application.SubmittedAtUtc,
        application.ReviewedAtUtc);
}
