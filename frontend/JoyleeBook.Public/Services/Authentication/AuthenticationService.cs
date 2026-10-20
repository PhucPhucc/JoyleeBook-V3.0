using JoyleeBook.Public.Interfaces;
using JoyleeBook.Web.Shared.Models.Authentication;
using JoyleeBook.Web.Shared.Models.Common;
using JoyleeBook.Public.Services.Common;

namespace JoyleeBook.Public.Services.Authentication;

public sealed class AuthenticationService : IAuthenticationService
{
    private readonly IApiClient _apiClient;
    private readonly IAuthSessionStore _sessionStore;
    private readonly IAppLocalizer _text;
    private Task? _initialization;

    public AuthenticationService(IApiClient apiClient, IAuthSessionStore sessionStore, IAppLocalizer text)
    {
        _apiClient = apiClient;
        _sessionStore = sessionStore;
        _text = text;
        // Store đổi phiên cả khi tự làm mới hoặc khi refresh token bị từ chối; UI cần biết các trường hợp đó.
        sessionStore.SessionChanged += () => SessionChanged?.Invoke();
    }

    public event Action? SessionChanged;

    // Access token hết hạn vẫn tính là đăng nhập khi còn refresh token; request kế tiếp sẽ tự làm mới.
    public bool IsSignedIn => _sessionStore.Current is { } session
        && (session.ExpiresAtUtc > DateTimeOffset.UtcNow || _sessionStore.CanRefresh);
    public Guid? UserId => IsSignedIn ? JwtClaimReader.TryReadUserId(_sessionStore.Current!.AccessToken) : null;
    public string? Username => IsSignedIn ? _sessionStore.Current!.Username : null;
    public string? Role => IsSignedIn ? JwtClaimReader.TryReadRole(_sessionStore.Current!.AccessToken) : null;
    public bool CanManageSeries => UserRoles.CanManageSeries(Role);
    public bool CanManageUsers => UserRoles.CanManageUsers(Role);

    // Header, layout và trang cùng gọi khi render lần đầu; tất cả phải chờ cùng một lần làm mới token.
    public Task InitializeAsync(CancellationToken cancellationToken = default) =>
        _initialization ??= InitializeCoreAsync(cancellationToken);

    private async Task InitializeCoreAsync(CancellationToken cancellationToken)
    {
        try
        {
            // Tải lại trang sau khi access token cookie hết hạn: đổi refresh token cookie lấy token mới ngay.
            var session = await _sessionStore.GetValidAsync(cancellationToken: cancellationToken);
            if (session is not null && !HasValidIdentity(session.AccessToken))
            {
                await _sessionStore.ClearAsync(cancellationToken);
                return;
            }
        }
        catch
        {
            _initialization = null;
            throw;
        }

        SessionChanged?.Invoke();
    }

    public async Task<ApiResponse<SignInResponse>> SignInAsync(
        SignInRequest request,
        CancellationToken cancellationToken = default)
    {
        var response = await _apiClient.PostAsync<SignInResponse>(
            "/api/auth/sign-in",
            request,
            cancellationToken);

        if (!response.IsSuccess || response.Data is null)
        {
            return response;
        }

        if (JwtClaimReader.TryReadUserId(response.Data.AccessToken) is null)
        {
            return ApiResponse<SignInResponse>.Fail(
                _text["Auth.Session.InvalidUserId"],
                StatusCodes.Status502BadGateway);
        }

        if (!UserRoles.IsKnown(JwtClaimReader.TryReadRole(response.Data.AccessToken)))
        {
            return ApiResponse<SignInResponse>.Fail(
                _text["Auth.Session.InvalidRole"],
                StatusCodes.Status502BadGateway);
        }

        return await StoreSessionAsync(response, cancellationToken);
    }

    public async Task<ApiResponse<SignInResponse>> SignInWithGoogleAsync(
        string idToken,
        CancellationToken cancellationToken = default)
    {
        var response = await _apiClient.PostAsync<SignInResponse>(
            "/api/auth/google",
            new { idToken },
            cancellationToken);

        if (!response.IsSuccess || response.Data is null)
        {
            return response;
        }

        var username = JwtClaimReader.TryReadUsername(response.Data.AccessToken);
        if (!HasValidIdentity(response.Data.AccessToken) || string.IsNullOrWhiteSpace(username))
        {
            return ApiResponse<SignInResponse>.Fail(
                _text["Auth.Session.InvalidIdentity"],
                StatusCodes.Status502BadGateway);
        }

        return await StoreSessionAsync(response, cancellationToken);
    }

    public async Task<bool> ApplySessionAsync(
        SignInResponse response,
        CancellationToken cancellationToken = default)
    {
        if (_sessionStore.Current is null || !HasValidIdentity(response.AccessToken))
        {
            return false;
        }

        return await _sessionStore.SetAsync(response, cancellationToken);
    }

    public async Task<ApiResponse<SignInResponse>> SignUpAsync(
        SignUpRequest request,
        CancellationToken cancellationToken = default)
    {
        var response = await _apiClient.PostAsync<SignInResponse>(
            "/api/auth/sign-up",
            request,
            cancellationToken);

        if (!response.IsSuccess || response.Data is null)
        {
            return response;
        }

        if (!HasValidIdentity(response.Data.AccessToken))
        {
            return ApiResponse<SignInResponse>.Fail(
                _text["Auth.Session.InvalidIdentity"],
                StatusCodes.Status502BadGateway);
        }

        return await StoreSessionAsync(response, cancellationToken);
    }

    public async Task<ApiResponse<bool>> SignOutAsync(CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken);
        // Cần access token còn hạn để API thu hồi cả phiên refresh token gắn với nó.
        var session = await _sessionStore.GetValidAsync(cancellationToken: cancellationToken);
        if (session is null)
        {
            await ClearSessionAsync(cancellationToken);
            return ApiResponse<bool>.Success(true, StatusCodes.Status204NoContent);
        }

        var response = await _apiClient.PostNoContentAsync(
            "/api/auth/sign-out",
            session.AccessToken,
            cancellationToken);

        if (response.IsSuccess || response.StatusCode == StatusCodes.Status401Unauthorized)
        {
            await ClearSessionAsync(cancellationToken);
            return ApiResponse<bool>.Success(true, response.StatusCode);
        }

        return response;
    }

    public async Task ClearSessionAsync(CancellationToken cancellationToken = default)
    {
        _initialization ??= Task.CompletedTask;
        await _sessionStore.ClearAsync(cancellationToken);
    }

    private static bool HasValidIdentity(string accessToken) =>
        JwtClaimReader.TryReadUserId(accessToken) is not null
        && UserRoles.IsKnown(JwtClaimReader.TryReadRole(accessToken));

    private async Task<ApiResponse<SignInResponse>> StoreSessionAsync(
        ApiResponse<SignInResponse> response,
        CancellationToken cancellationToken)
    {
        _initialization ??= Task.CompletedTask;
        return await _sessionStore.SetAsync(response.Data!, cancellationToken)
            ? response
            : ApiResponse<SignInResponse>.Fail(_text["Auth.Session.InvalidIdentity"], StatusCodes.Status502BadGateway);
    }
}
