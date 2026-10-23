using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.Extensions.Logging;

namespace JoyleeBook.Web.Shared.Auth;

/// <summary>
/// Trạng thái đăng nhập của circuit. Framework đặt trạng thái ban đầu từ cookie; circuit cập nhật khi đăng nhập,
/// đổi role hoặc đăng xuất. Mỗi phút kiểm tra lại phiên trong <see cref="SessionStore"/> để bắt việc
/// đăng xuất hoặc đổi role ở tab khác.
/// </summary>
public sealed class JoyleeAuthenticationStateProvider : RevalidatingServerAuthenticationStateProvider
{
    private static readonly ClaimsPrincipal Anonymous = new(new ClaimsIdentity());
    private readonly SessionStore _sessions;

    public JoyleeAuthenticationStateProvider(ILoggerFactory loggerFactory, SessionStore sessions)
        : base(loggerFactory)
    {
        _sessions = sessions;
        AuthenticationStateChanged += Track;
    }

    /// <summary>Người dùng hiện tại, đọc đồng bộ được trong lúc render.</summary>
    public ClaimsPrincipal CurrentUser { get; private set; } = Anonymous;

    protected override TimeSpan RevalidationInterval => TimeSpan.FromMinutes(1);

    public void SetSession(string sessionId) => Set(_sessions.GetPrincipal(sessionId) ?? Anonymous);

    public void SetAnonymous() => Set(Anonymous);

    protected override Task<bool> ValidateAuthenticationStateAsync(
        AuthenticationState authenticationState,
        CancellationToken cancellationToken)
    {
        var sessionId = authenticationState.User.FindFirstValue(SessionStore.SessionIdClaimType);
        if (sessionId is null || _sessions.GetPrincipal(sessionId) is not { } current)
        {
            return Task.FromResult(false);
        }

        // Tab khác của cùng phiên vừa đổi role (ví dụ lên Author): cập nhật claims cho circuit này.
        if (current.Identity?.Name != authenticationState.User.Identity?.Name
            || current.FindFirstValue(ClaimTypes.Role) != authenticationState.User.FindFirstValue(ClaimTypes.Role))
        {
            Set(current);
        }

        return Task.FromResult(true);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            AuthenticationStateChanged -= Track;
        }

        base.Dispose(disposing);
    }

    private void Set(ClaimsPrincipal user) =>
        SetAuthenticationState(Task.FromResult(new AuthenticationState(user)));

    // Framework và Set luôn truyền Task đã hoàn tất; vẫn chờ nếu không phải để không bỏ sót trạng thái.
    private void Track(Task<AuthenticationState> state)
    {
        if (state.IsCompletedSuccessfully)
        {
            CurrentUser = state.Result.User;
            return;
        }

        _ = TrackAsync(state);
    }

    private async Task TrackAsync(Task<AuthenticationState> state) => CurrentUser = (await state).User;
}
