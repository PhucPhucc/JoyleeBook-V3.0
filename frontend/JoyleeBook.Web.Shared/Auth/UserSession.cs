using System.Security.Claims;

namespace JoyleeBook.Web.Shared.Auth;

/// <summary>Phiên của circuit hoặc request hiện tại, xác định bằng claim session id.</summary>
public sealed class UserSession
{
    private readonly JoyleeAuthenticationStateProvider _authenticationState;
    private readonly SessionStore _sessions;

    public UserSession(JoyleeAuthenticationStateProvider authenticationState, SessionStore sessions)
    {
        _authenticationState = authenticationState;
        _sessions = sessions;
    }

    public string? SessionId => _authenticationState.CurrentUser.FindFirstValue(SessionStore.SessionIdClaimType);

    public async Task<SessionAccessToken?> GetAccessTokenAsync(
        bool forceRefresh = false,
        CancellationToken cancellationToken = default)
    {
        if (SessionId is not { } sessionId)
        {
            return null;
        }

        var token = await _sessions.GetAccessTokenAsync(sessionId, forceRefresh, cancellationToken);
        if (token is null && !_sessions.Exists(sessionId))
        {
            // Refresh token bị từ chối hoặc phiên đã bị xóa: báo cho UI là đã đăng xuất.
            _authenticationState.SetAnonymous();
        }

        return token;
    }
}
