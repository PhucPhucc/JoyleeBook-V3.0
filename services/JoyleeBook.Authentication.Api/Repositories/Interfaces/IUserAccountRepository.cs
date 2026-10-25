using JoyleeBook.Authentication.Api.Entities;

namespace JoyleeBook.Authentication.Api.Repositories.Interfaces;

public sealed record UserAccountStats(int Total, int Active, int Banned, int Admins);

public interface IUserAccountRepository
{
    Task<IReadOnlyList<UserAccount>> GetAllAsync(CancellationToken cancellationToken);

    IQueryable<UserAccount> Query();
    Task<UserAccountStats> GetStatsAsync(CancellationToken cancellationToken);
    Task<DTOs.SystemUserStatisticsResponse> GetSystemStatisticsAsync(DateTimeOffset? fromDate, CancellationToken cancellationToken);

    Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<UserAccount>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken);

    Task<UserAccount?> FindByNormalizedUsernameAsync(
        string normalizedUsername,
        CancellationToken cancellationToken);

    Task<UserAccount?> FindByGoogleSubjectAsync(
        string googleSubject,
        CancellationToken cancellationToken);

    /// <summary>So khớp không phân biệt hoa thường; bỏ qua tài khoản <paramref name="excludeUserId"/>.</summary>
    Task<bool> IsEmailTakenAsync(
        string email,
        Guid? excludeUserId,
        CancellationToken cancellationToken);

    Task<bool> CreateAsync(
        UserAccount account,
        CancellationToken cancellationToken);

    Task UpdatePasswordHashAsync(
        UserAccount account,
        string passwordHash,
        CancellationToken cancellationToken);

    Task<bool> UpdateAsync(UserAccount account, CancellationToken cancellationToken);

    Task DeleteAsync(UserAccount account, CancellationToken cancellationToken);
}
