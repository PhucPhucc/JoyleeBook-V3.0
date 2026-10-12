using JoyleeBook.Web.Interfaces;
using JoyleeBook.Web.Models.Authentication;
using JoyleeBook.Web.Models.Common;
using JoyleeBook.Web.Services.Common;

namespace JoyleeBook.Web.Services.Authentication;

public sealed class AuthenticationService(
    IApiClient apiClient,
    IAuthSessionStore sessionStore,
    IAppLocalizer text) : IAuthenticationService
{
    private BrowserAuthSession? _session;
    private bool _initialized;

    public event Action? SessionChanged;

    public bool IsSignedIn => _session is not null && _session.ExpiresAtUtc > DateTimeOffset.UtcNow;
    public Guid? UserId => IsSignedIn ? JwtClaimReader.TryReadUserId(_session!.AccessToken) : null;
    public string? Username => IsSignedIn ? _session!.Username : null;
    public string? Role => IsSignedIn ? JwtClaimReader.TryReadRole(_session!.AccessToken) : null;
    public bool CanManageSeries => UserRoles.CanManageSeries(Role);
    public bool CanManageUsers => UserRoles.CanManageUsers(Role);

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (_initialized)
        {
            return;
        }

        _session = await sessionStore.GetAsync(cancellationToken);
        _initialized = true;

        if (_session is not null && _session.ExpiresAtUtc <= DateTimeOffset.UtcNow)
        {
            await ClearSessionAsync(cancellationToken);
            return;
        }

        if (_session is not null && (UserId is null || !UserRoles.IsKnown(Role)))
        {
            await ClearSessionAsync(cancellationToken);
            return;
        }

        SessionChanged?.Invoke();
    }

    public async Task<ApiResponse<SignInResponse>> SignInAsync(
        SignInRequest request,
        CancellationToken cancellationToken = default)
    {
        var response = await apiClient.PostAsync<SignInResponse>(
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
                text["Auth.Session.InvalidUserId"],
                StatusCodes.Status502BadGateway);
        }

        if (!UserRoles.IsKnown(JwtClaimReader.TryReadRole(response.Data.AccessToken)))
        {
            return ApiResponse<SignInResponse>.Fail(
                text["Auth.Session.InvalidRole"],
                StatusCodes.Status502BadGateway);
        }

        await StoreSessionAsync(response.Data, request.Username.Trim(), cancellationToken);
        return response;
    }

    public async Task<ApiResponse<SignInResponse>> SignInWithGoogleAsync(
        string idToken,
        CancellationToken cancellationToken = default)
    {
        var response = await apiClient.PostAsync<SignInResponse>(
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
                text["Auth.Session.InvalidIdentity"],
                StatusCodes.Status502BadGateway);
        }

        await StoreSessionAsync(response.Data, username, cancellationToken);
        return response;
    }

    public async Task<bool> ApplySessionAsync(
        SignInResponse response,
        CancellationToken cancellationToken = default)
    {
        if (_session is null || !HasValidIdentity(response.AccessToken))
        {
            return false;
        }

        await StoreSessionAsync(response, _session.Username, cancellationToken);
        return true;
    }

    public async Task<ApiResponse<SignInResponse>> SignUpAsync(
        SignUpRequest request,
        CancellationToken cancellationToken = default)
    {
        var response = await apiClient.PostAsync<SignInResponse>(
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
                text["Auth.Session.InvalidIdentity"],
                StatusCodes.Status502BadGateway);
        }

        await StoreSessionAsync(response.Data, request.Username.Trim(), cancellationToken);
        return response;
    }

    public async Task<ApiResponse<bool>> SignOutAsync(CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken);
        if (_session is null)
        {
            return ApiResponse<bool>.Success(true, StatusCodes.Status204NoContent);
        }

        var response = await apiClient.PostNoContentAsync(
            "/api/auth/sign-out",
            _session.AccessToken,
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
        _session = null;
        _initialized = true;
        await sessionStore.ClearAsync(cancellationToken);
        SessionChanged?.Invoke();
    }

    private static bool HasValidIdentity(string accessToken) =>
        JwtClaimReader.TryReadUserId(accessToken) is not null
        && UserRoles.IsKnown(JwtClaimReader.TryReadRole(accessToken));

    private async Task StoreSessionAsync(
        SignInResponse response,
        string username,
        CancellationToken cancellationToken)
    {
        _session = new BrowserAuthSession(response.AccessToken, username, response.ExpiresAtUtc);
        _initialized = true;
        await sessionStore.SetAsync(_session, cancellationToken);
        SessionChanged?.Invoke();
    }
}
