using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Web.Shared.Models.User;

namespace JoyleeBook.Web.Shared.Clients.Interfaces;

public interface IUserClient
{
    Task<ApiResponse<UserStatsResponse>> GetStatsAsync(CancellationToken cancellationToken = default);
    Task<ApiResponse<ODataPage<UserResponse>>> QueryAsync(UserQuery query, CancellationToken cancellationToken = default);
    Task<ApiResponse<UserResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    /// <summary>Admin và Censor đổi tối đa 100 Id thành username.</summary>
    Task<ApiResponse<IReadOnlyList<UserSummaryResponse>>> LookupAsync(IEnumerable<Guid> ids,
        CancellationToken cancellationToken = default);
    Task<ApiResponse<UserResponse>> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default);
    Task<ApiResponse<UserResponse>> UpdateAsync(Guid id, UpdateUserRequest request, CancellationToken cancellationToken = default);
    Task<ApiResponse<UserResponse>> SetStatusAsync(Guid id, bool isActive, CancellationToken cancellationToken = default);
    Task<ApiResponse<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
