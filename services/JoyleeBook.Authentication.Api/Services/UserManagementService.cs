using AutoMapper;
using AutoMapper.QueryableExtensions;
using Microsoft.AspNetCore.Identity;
using JoyleeBook.Authentication.Api.Constants;
using JoyleeBook.Authentication.Api.DTOs;
using JoyleeBook.Authentication.Api.DTOs.Requests;
using JoyleeBook.Authentication.Api.DTOs.Responses;
using JoyleeBook.Authentication.Api.Entities;
using JoyleeBook.Authentication.Api.Hubs;
using JoyleeBook.Authentication.Api.Repositories.Interfaces;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Services;

public sealed class UserManagementService : IUserManagementService
{
    private readonly IUserAccountRepository _userAccounts;
    private readonly IPasswordHasher<UserAccount> _passwordHasher;
    private readonly IAccountSessionNotifier _sessionNotifier;
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly IMapper _mapper;
    private readonly TimeProvider _timeProvider;

    public UserManagementService(
        IUserAccountRepository userAccounts,
        IPasswordHasher<UserAccount> passwordHasher,
        IAccountSessionNotifier sessionNotifier,
        IRefreshTokenService refreshTokenService,
        IMapper mapper,
        TimeProvider timeProvider)
    {
        _userAccounts = userAccounts;
        _passwordHasher = passwordHasher;
        _sessionNotifier = sessionNotifier;
        _refreshTokenService = refreshTokenService;
        _mapper = mapper;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<UserResponse>> GetAllAsync(CancellationToken cancellationToken) =>
        _mapper.Map<IReadOnlyList<UserResponse>>(await _userAccounts.GetAllAsync(cancellationToken));

    public IQueryable<UserQueryItem> Query() =>
        _userAccounts.Query().ProjectTo<UserQueryItem>(_mapper.ConfigurationProvider);

    public async Task<UserStatsResponse> GetStatsAsync(CancellationToken cancellationToken)
    {
        var stats = await _userAccounts.GetStatsAsync(cancellationToken);
        return _mapper.Map<UserStatsResponse>(stats);
    }

    public async Task<SystemUserStatisticsResponse> GetSystemStatisticsAsync(string? period, CancellationToken cancellationToken)
    {
        var fromDate = ParsePeriod(period);
        return await _userAccounts.GetSystemStatisticsAsync(fromDate, cancellationToken);
    }

    private static DateTimeOffset? ParsePeriod(string? period) =>
        period?.ToLowerInvariant() switch
        {
            "today" => DateTimeOffset.UtcNow.Date,
            "7d" => DateTimeOffset.UtcNow.AddDays(-7),
            "30d" => DateTimeOffset.UtcNow.AddDays(-30),
            "90d" => DateTimeOffset.UtcNow.AddDays(-90),
            _ => null
        };

    public async Task<UserResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var account = await _userAccounts.FindByIdAsync(id, cancellationToken);
        return account is null ? null : ToResponse(account);
    }

    // Id không tồn tại (ví dụ tài khoản đã xóa) bị bỏ qua; client tự hiển thị giá trị dự phòng.
    public async Task<IReadOnlyList<UserSummaryResponse>> GetSummariesAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken) =>
        ids.Count == 0
            ? []
            : _mapper.Map<IReadOnlyList<UserSummaryResponse>>(
                await _userAccounts.GetByIdsAsync(ids, cancellationToken));

    public async Task<UserManagementResult<UserResponse>> CreateAsync(
        CreateUserRequest request,
        CancellationToken cancellationToken)
    {
        var role = UserRoles.Normalize(request.Role);
        if (role is null)
        {
            return UserManagementResult<UserResponse>.Failure(UserManagementError.InvalidRole);
        }

        var username = request.Username.Trim();
        var normalizedUsername = username.ToUpperInvariant();
        if (await _userAccounts.FindByNormalizedUsernameAsync(normalizedUsername, cancellationToken) is not null)
        {
            return UserManagementResult<UserResponse>.Failure(UserManagementError.DuplicateUsername);
        }

        var account = new UserAccount
        {
            Id = Guid.NewGuid(),
            Username = username,
            NormalizedUsername = normalizedUsername,
            Role = role,
            IsActive = true,
            CreatedAtUtc = _timeProvider.GetUtcNow()
        };
        account.PasswordHash = _passwordHasher.HashPassword(account, request.Password);

        return await _userAccounts.CreateAsync(account, cancellationToken)
            ? UserManagementResult<UserResponse>.Success(ToResponse(account))
            : UserManagementResult<UserResponse>.Failure(UserManagementError.DuplicateUsername);
    }

    public async Task<UserManagementResult<UserResponse>> UpdateAsync(
        Guid id,
        Guid currentUserId,
        UpdateUserRequest request,
        CancellationToken cancellationToken)
    {
        var role = UserRoles.Normalize(request.Role);
        if (role is null)
        {
            return UserManagementResult<UserResponse>.Failure(UserManagementError.InvalidRole);
        }

        if (id == currentUserId && role != UserRoles.Admin)
        {
            return UserManagementResult<UserResponse>.Failure(UserManagementError.SelfProtection);
        }

        var account = await _userAccounts.FindByIdAsync(id, cancellationToken);
        if (account is null)
        {
            return UserManagementResult<UserResponse>.Failure(UserManagementError.NotFound);
        }

        var username = request.Username.Trim();
        var normalizedUsername = username.ToUpperInvariant();
        var duplicate = await _userAccounts.FindByNormalizedUsernameAsync(normalizedUsername, cancellationToken);
        if (duplicate is not null && duplicate.Id != id)
        {
            return UserManagementResult<UserResponse>.Failure(UserManagementError.DuplicateUsername);
        }

        var roleChanged = account.Role != role;
        var passwordChanged = !string.IsNullOrEmpty(request.Password);
        account.Username = username;
        account.NormalizedUsername = normalizedUsername;
        account.Role = role;
        if (!string.IsNullOrEmpty(request.Password))
        {
            account.PasswordHash = _passwordHasher.HashPassword(account, request.Password);
        }

        if (!await _userAccounts.UpdateAsync(account, cancellationToken))
        {
            return UserManagementResult<UserResponse>.Failure(UserManagementError.DuplicateUsername);
        }

        if (roleChanged || passwordChanged)
        {
            await _refreshTokenService.RevokeAllForUserAsync(account.Id, cancellationToken);
        }

        // Tokens carry the old role and are now rejected by token validation, so end live sessions too.
        if (roleChanged)
        {
            await _sessionNotifier.ForceLogoutAsync(account.Id, ForceLogoutReasons.RoleChanged);
        }

        return UserManagementResult<UserResponse>.Success(ToResponse(account));
    }

    public async Task<UserManagementResult<UserResponse>> SetStatusAsync(
        Guid id,
        Guid currentUserId,
        UpdateUserStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (id == currentUserId && !request.IsActive)
        {
            return UserManagementResult<UserResponse>.Failure(UserManagementError.SelfProtection);
        }

        var account = await _userAccounts.FindByIdAsync(id, cancellationToken);
        if (account is null)
        {
            return UserManagementResult<UserResponse>.Failure(UserManagementError.NotFound);
        }

        var banned = account.IsActive && !request.IsActive;
        account.IsActive = request.IsActive;
        await _userAccounts.UpdateAsync(account, cancellationToken);
        if (banned)
        {
            await _refreshTokenService.RevokeAllForUserAsync(account.Id, cancellationToken);
            await _sessionNotifier.ForceLogoutAsync(account.Id, ForceLogoutReasons.Banned);
        }

        return UserManagementResult<UserResponse>.Success(ToResponse(account));
    }

    public async Task<UserManagementError> DeleteAsync(
        Guid id,
        Guid currentUserId,
        CancellationToken cancellationToken)
    {
        if (id == currentUserId)
        {
            return UserManagementError.SelfProtection;
        }

        var account = await _userAccounts.FindByIdAsync(id, cancellationToken);
        if (account is null)
        {
            return UserManagementError.NotFound;
        }

        await _userAccounts.DeleteAsync(account, cancellationToken);
        await _sessionNotifier.ForceLogoutAsync(account.Id, ForceLogoutReasons.Deleted);
        return UserManagementError.None;
    }

    private UserResponse ToResponse(UserAccount account) => _mapper.Map<UserResponse>(account);
}
