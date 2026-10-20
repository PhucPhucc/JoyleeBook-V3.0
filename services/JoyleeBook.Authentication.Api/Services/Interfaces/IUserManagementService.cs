using JoyleeBook.Authentication.Api.DTOs;
using JoyleeBook.Authentication.Api.DTOs.Requests;
using JoyleeBook.Authentication.Api.DTOs.Responses;

namespace JoyleeBook.Authentication.Api.Services.Interfaces;

public enum UserManagementError
{
    None,
    NotFound,
    DuplicateUsername,
    InvalidRole,
    SelfProtection
}

public sealed record UserManagementResult<T>(T? Value, UserManagementError Error)
{
    public static UserManagementResult<T> Success(T value) => new(value, UserManagementError.None);
    public static UserManagementResult<T> Failure(UserManagementError error) => new(default, error);
}

public interface IUserManagementService
{
    Task<IReadOnlyList<UserResponse>> GetAllAsync(CancellationToken cancellationToken);
    IQueryable<UserQueryItem> Query();
    Task<UserStatsResponse> GetStatsAsync(CancellationToken cancellationToken);
    Task<SystemUserStatisticsResponse> GetSystemStatisticsAsync(string? period, CancellationToken cancellationToken);
    Task<UserResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<UserSummaryResponse>> GetSummariesAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken);
    Task<UserManagementResult<UserResponse>> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken);
    Task<UserManagementResult<UserResponse>> UpdateAsync(
        Guid id,
        Guid currentUserId,
        UpdateUserRequest request,
        CancellationToken cancellationToken);
    Task<UserManagementResult<UserResponse>> SetStatusAsync(
        Guid id,
        Guid currentUserId,
        UpdateUserStatusRequest request,
        CancellationToken cancellationToken);
    Task<UserManagementError> DeleteAsync(Guid id, Guid currentUserId, CancellationToken cancellationToken);
}
