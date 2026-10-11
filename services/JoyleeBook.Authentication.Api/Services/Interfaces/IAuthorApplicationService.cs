using JoyleeBook.Authentication.Api.DTOs;

namespace JoyleeBook.Authentication.Api.Services.Interfaces;

public enum AuthorApplicationError
{
    None,
    NotFound,
    NotEligible,
    AlreadyPending,
    AlreadyReviewed,
    InvalidStatus
}

public sealed record AuthorApplicationResult<T>(T? Value, AuthorApplicationError Error)
{
    public static AuthorApplicationResult<T> Success(T value) => new(value, AuthorApplicationError.None);
    public static AuthorApplicationResult<T> Failure(AuthorApplicationError error) => new(default, error);
}

public interface IAuthorApplicationService
{
    Task<AuthorApplicationResponse?> GetMineAsync(Guid userId, CancellationToken cancellationToken);

    Task<AuthorApplicationResult<AuthorApplicationResponse>> SubmitAsync(
        Guid userId,
        SubmitAuthorApplicationRequest request,
        CancellationToken cancellationToken);

    Task<AuthorApplicationResult<IReadOnlyList<AuthorApplicationResponse>>> ListAsync(
        string? status,
        CancellationToken cancellationToken);

    Task<int> CountPendingAsync(CancellationToken cancellationToken);

    Task<AuthorApplicationResult<AuthorApplicationResponse>> ApproveAsync(
        Guid id,
        Guid reviewerId,
        ReviewAuthorApplicationRequest request,
        CancellationToken cancellationToken);

    Task<AuthorApplicationResult<AuthorApplicationResponse>> RejectAsync(
        Guid id,
        Guid reviewerId,
        ReviewAuthorApplicationRequest request,
        CancellationToken cancellationToken);
}
