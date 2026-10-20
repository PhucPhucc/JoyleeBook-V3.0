using JoyleeBook.Public.Interfaces;
using JoyleeBook.Web.Shared.Models.Authentication;
using Microsoft.JSInterop;

namespace JoyleeBook.Public.Services.Authentication;

public sealed class CookieAuthSessionStore(
    IHttpContextAccessor httpContextAccessor,
    IJSRuntime jsRuntime,
    AuthTicketStore tickets,
    ILogger<CookieAuthSessionStore> logger) : IAuthSessionStore, IDisposable
{
    private static readonly TimeSpan RefreshBeforeExpiry = TimeSpan.FromMinutes(1);
    private readonly SemaphoreSlim _gate = new(1, 1);
    private BrowserAuthSession? _session;
    private bool _canRefresh;
    private bool _captured;

    public event Action? SessionChanged;

    public BrowserAuthSession? Current
    {
        get
        {
            CaptureRequestCookies();
            return _session;
        }
    }

    public bool CanRefresh
    {
        get
        {
            CaptureRequestCookies();
            return _canRefresh;
        }
    }

    /// <summary>
    /// Đọc cookie từ request mở circuit (hoặc request prerender). HttpContext chỉ đúng lúc kết nối SignalR bắt đầu
    /// nên AuthSessionCircuitHandler gọi hàm này ngay khi circuit mở; sau đó circuit tự giữ phiên trong bộ nhớ.
    /// </summary>
    public void CaptureRequestCookies()
    {
        if (_captured)
        {
            return;
        }

        _captured = true;
        var cookies = httpContextAccessor.HttpContext?.Request.Cookies;
        if (cookies is null)
        {
            return;
        }

        _canRefresh = !string.IsNullOrEmpty(cookies[AuthCookies.RefreshToken]);
        _session = CreateSession(cookies[AuthCookies.AccessToken]);
    }

    public async Task<BrowserAuthSession?> GetValidAsync(
        bool forceRefresh = false,
        CancellationToken cancellationToken = default)
    {
        CaptureRequestCookies();
        var observed = _session;
        if (!forceRefresh && IsFresh(observed))
        {
            return observed;
        }

        var changed = false;
        await _gate.WaitAsync(cancellationToken);
        try
        {
            // Một request khác của circuit có thể vừa làm mới xong trong lúc chờ.
            if (!ReferenceEquals(_session, observed) || !_canRefresh)
            {
                return Usable(_session);
            }

            var result = await RefreshThroughBrowserAsync(cancellationToken);
            switch (result.Status)
            {
                case AuthRefreshStatus.Succeeded:
                    _session = CreateSession(result.Response!.AccessToken);
                    _canRefresh = _session is not null;
                    changed = true;
                    break;
                case AuthRefreshStatus.Rejected:
                    // Endpoint đã xóa cookie; phiên kết thúc trên mọi tab ở lần làm mới kế tiếp.
                    _session = null;
                    _canRefresh = false;
                    changed = true;
                    break;
            }

            return Usable(_session);
        }
        finally
        {
            _gate.Release();
            if (changed)
            {
                SessionChanged?.Invoke();
            }
        }
    }

    public async Task<bool> SetAsync(SignInResponse response, CancellationToken cancellationToken = default)
    {
        var session = CreateSession(response.AccessToken);
        if (session is null)
        {
            return false;
        }

        await _gate.WaitAsync(cancellationToken);
        try
        {
            _captured = true;
            _session = session;
            _canRefresh = true;
            await InvokeBrowserAsync("joyleeAuth.persist", tickets.Issue(response), cancellationToken);
        }
        finally
        {
            _gate.Release();
        }

        SessionChanged?.Invoke();
        return true;
    }

    public async Task ClearAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            _captured = true;
            _session = null;
            _canRefresh = false;
            await InvokeBrowserAsync("joyleeAuth.clear", null, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }

        SessionChanged?.Invoke();
    }

    public void Dispose() => _gate.Dispose();

    private async Task<AuthRefreshResult> RefreshThroughBrowserAsync(CancellationToken cancellationToken)
    {
        // Refresh token chỉ có trong cookie HttpOnly nên trình duyệt phải gửi request; kết quả quay về qua ticket.
        var ticket = tickets.Reserve();
        int status;
        try
        {
            status = await jsRuntime.InvokeAsync<int>("joyleeAuth.refresh", cancellationToken, ticket);
        }
        catch (Exception exception) when (IsBrowserUnavailable(exception, cancellationToken))
        {
            tickets.Collect(ticket);
            logger.LogDebug(exception, "Could not refresh the session through the browser.");
            return new AuthRefreshResult(AuthRefreshStatus.Unavailable);
        }

        var response = tickets.Collect(ticket);
        return status switch
        {
            StatusCodes.Status204NoContent when response is not null => new AuthRefreshResult(AuthRefreshStatus.Succeeded, response),
            StatusCodes.Status401Unauthorized => new AuthRefreshResult(AuthRefreshStatus.Rejected),
            _ => new AuthRefreshResult(AuthRefreshStatus.Unavailable)
        };
    }

    private async Task InvokeBrowserAsync(string identifier, string? ticket, CancellationToken cancellationToken)
    {
        try
        {
            var succeeded = ticket is null
                ? await jsRuntime.InvokeAsync<bool>(identifier, cancellationToken)
                : await jsRuntime.InvokeAsync<bool>(identifier, cancellationToken, ticket);
            if (!succeeded)
            {
                logger.LogWarning("The browser could not update the authentication cookies ({Operation}).", identifier);
            }
        }
        catch (Exception exception) when (IsBrowserUnavailable(exception, cancellationToken))
        {
            // Circuit vẫn giữ phiên trong bộ nhớ; cookie chỉ ảnh hưởng lần tải trang sau.
            logger.LogWarning(exception, "Could not update the authentication cookies ({Operation}).", identifier);
        }
    }

    private static bool IsBrowserUnavailable(Exception exception, CancellationToken cancellationToken) =>
        exception is JSException or JSDisconnectedException or InvalidOperationException
        || (exception is TaskCanceledException && !cancellationToken.IsCancellationRequested);

    private static bool IsFresh(BrowserAuthSession? session) =>
        session is not null && session.ExpiresAtUtc - RefreshBeforeExpiry > DateTimeOffset.UtcNow;

    private static BrowserAuthSession? Usable(BrowserAuthSession? session) =>
        session is not null && session.ExpiresAtUtc > DateTimeOffset.UtcNow ? session : null;

    private static BrowserAuthSession? CreateSession(string? accessToken)
    {
        if (string.IsNullOrEmpty(accessToken))
        {
            return null;
        }

        var username = JwtClaimReader.TryReadUsername(accessToken);
        var expiresAtUtc = JwtClaimReader.TryReadExpiresAt(accessToken);
        return string.IsNullOrWhiteSpace(username) || expiresAtUtc is null
            ? null
            : new BrowserAuthSession(accessToken, username, expiresAtUtc.Value);
    }
}
