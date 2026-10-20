using System.Security.Claims;

namespace JoyleeBook.Web.Shared.Auth;

/// <summary>Phiên của circuit hoặc request hiện tại, xác định bằng claim session id.</summary>
public sealed class UserSession(JoyleeAuthenticationStateProvider authenticationState, SessionStore sessions)
{
    public string? SessionId => authenticationState.CurrentUser.FindFirstValue(SessionStore.SessionIdClaimType);

    public async Task<SessionAccessToken?> GetAccessTokenAsync(
        bool forceRefresh = false,
        CancellationToken cancellationToken = default)
    {
        if (SessionId is not { } sessionId)
        {
            return null;
        }

        var token = await sessions.GetAccessTokenAsync(sessionId, forceRefresh, cancellationToken);
        if (token is null && !sessions.Exists(sessionId))
        {
            // Refresh token bị từ chối hoặc phiên đã bị xóa: báo cho UI là đã đăng xuất.
            authenticationState.SetAnonymous();
        }

        return token;
    }
}
