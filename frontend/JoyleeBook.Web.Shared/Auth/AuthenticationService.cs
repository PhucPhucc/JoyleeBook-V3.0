using System.Security.Claims;
using JoyleeBook.Web.Shared.Http;
using JoyleeBook.Web.Shared.Models.Authentication;
using JoyleeBook.Web.Shared.Models.Common;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http;

namespace JoyleeBook.Web.Shared.Auth;

public sealed class AuthenticationService : IAuthenticationService, IDisposable
{
    private readonly IApiClient _apiClient;
    private readonly JoyleeAuthenticationStateProvider _authenticationState;
    private readonly SessionStore _sessions;
    private readonly UserSession _session;
    private readonly LoginCodeStore _loginCodes;
    private readonly IAppLocalizer _text;

    public AuthenticationService(
        IApiClient apiClient,
        JoyleeAuthenticationStateProvider authenticationState,
        SessionStore sessions,
        UserSession session,
        LoginCodeStore loginCodes,
        IAppLocalizer text)
    {
        _apiClient = apiClient;
        _authenticationState = authenticationState;
        _sessions = sessions;
        _session = session;
        _loginCodes = loginCodes;
        _text = text;
        _authenticationState.AuthenticationStateChanged += OnAuthenticationStateChanged;
    }

    public event Action? SessionChanged;

    private ClaimsPrincipal User => _authenticationState.CurrentUser;

    public bool IsSignedIn => _session.SessionId is { } sessionId && _sessions.Exists(sessionId);
    public Guid? UserId =>
        IsSignedIn && Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ? userId : null;
    public string? Username => IsSignedIn ? User.Identity?.Name : null;
    public string? Role => IsSignedIn ? User.FindFirstValue(ClaimTypes.Role) : null;
    public bool CanManageSeries => UserRoles.CanManageSeries(Role);
    public bool CanManageUsers => UserRoles.CanManageUsers(Role);

    // Framework đặt trạng thái từ cookie trước khi render; chỉ cần chờ trạng thái đó sẵn sàng.
    public Task InitializeAsync(CancellationToken cancellationToken = default) =>
        _authenticationState.GetAuthenticationStateAsync();

    public Task<ApiResponse<LoginCompletion>> SignUpAsync(
        SignUpRequest request,
        string? returnUrl,
        CancellationToken cancellationToken = default) =>
        BeginSessionAsync("/api/auth/sign-up", request, returnUrl, cancellationToken);

    public Task<ApiResponse<LoginCompletion>> SignInAsync(
        SignInRequest request,
        string? returnUrl,
        CancellationToken cancellationToken = default) =>
        BeginSessionAsync("/api/auth/sign-in", request, returnUrl, cancellationToken);

    public Task<ApiResponse<LoginCompletion>> SignInWithGoogleAsync(
        string idToken,
        string? returnUrl,
        CancellationToken cancellationToken = default) =>
        BeginSessionAsync("/api/auth/google", new { idToken }, returnUrl, cancellationToken);

    public Task<bool> ApplySessionAsync(
        SignInResponse response,
        CancellationToken cancellationToken = default)
    {
        if (_session.SessionId is not { } sessionId || !_sessions.Replace(sessionId, response))
        {
            return Task.FromResult(false);
        }

        _authenticationState.SetSession(sessionId);
        return Task.FromResult(true);
    }

    public async Task<ApiResponse<bool>> SignOutAsync(CancellationToken cancellationToken = default)
    {
        // Cần access token còn hạn để API thu hồi cả phiên refresh token gắn với nó.
        var accessToken = await _session.GetAccessTokenAsync(cancellationToken: cancellationToken);
        if (accessToken is null)
        {
            await ClearSessionAsync(cancellationToken);
            return ApiResponse<bool>.Success(true, StatusCodes.Status204NoContent);
        }

        var response = await _apiClient.PostNoContentAsync(
            "/api/auth/sign-out",
            accessToken.Value,
            cancellationToken);

        if (response.IsSuccess || response.StatusCode == StatusCodes.Status401Unauthorized)
        {
            await ClearSessionAsync(cancellationToken);
            return ApiResponse<bool>.Success(true, response.StatusCode);
        }

        return response;
    }

    public async Task DiscardLoginAsync(LoginCompletion completion, CancellationToken cancellationToken = default)
    {
        // Không mở phiên ở app này: bỏ mã và thu hồi refresh token vừa cấp để không để lại phiên mồ côi.
        if (_loginCodes.Redeem(completion.Code) is { } response)
        {
            await _apiClient.PostNoContentAsync("/api/auth/sign-out", response.AccessToken, cancellationToken);
        }
    }

    // Xóa phiên phía server; cookie còn lại trỏ tới phiên không tồn tại nên request sau coi như chưa đăng nhập.
    public Task ClearSessionAsync(CancellationToken cancellationToken = default)
    {
        if (_session.SessionId is { } sessionId)
        {
            _sessions.Remove(sessionId);
        }

        _authenticationState.SetAnonymous();
        return Task.CompletedTask;
    }

    public void Dispose() => _authenticationState.AuthenticationStateChanged -= OnAuthenticationStateChanged;

    private async Task<ApiResponse<LoginCompletion>> BeginSessionAsync(
        string url,
        object payload,
        string? returnUrl,
        CancellationToken cancellationToken)
    {
        var response = await _apiClient.PostAsync<SignInResponse>(url, payload, cancellationToken);
        if (!response.IsSuccess || response.Data is null)
        {
            return ApiResponse<LoginCompletion>.Fail(response.ErrorMessage ?? _text["Api.Unavailable"], response.StatusCode);
        }

        if (!SessionStore.HasValidIdentity(response.Data))
        {
            return ApiResponse<LoginCompletion>.Fail(_text["Auth.Session.InvalidIdentity"], StatusCodes.Status502BadGateway);
        }

        var code = _loginCodes.Issue(response.Data);
        return ApiResponse<LoginCompletion>.Success(
            new LoginCompletion(
                code,
                LocalUrl.OrDefault(returnUrl, "/"),
                JwtClaimReader.TryReadUsername(response.Data.AccessToken)!,
                JwtClaimReader.TryReadRole(response.Data.AccessToken)!),
            response.StatusCode);
    }

    private void OnAuthenticationStateChanged(Task<AuthenticationState> state) => SessionChanged?.Invoke();
}
