using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using JoyleeBook.Web.Shared.Models.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace JoyleeBook.Web.Shared.Auth;

/// <summary>Access token còn hạn của phiên, dùng để gắn Bearer khi gọi Gateway.</summary>
public sealed record SessionAccessToken(string Value, DateTimeOffset ExpiresAtUtc);

/// <summary>
/// Phiên đăng nhập phía server. Cookie chỉ chứa khóa phiên; token và claims nằm ở đây nên circuit đổi token
/// hoặc role bằng cách cập nhật store, không cần ghi lại cookie. Lưu trong bộ nhớ: restart app thì người dùng
/// đăng nhập lại và mỗi app chỉ chạy một instance.
/// </summary>
public sealed class SessionStore : ITicketStore
{
    private readonly IMemoryCache _cache;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<SessionStore> _logger;

    public SessionStore(
        IMemoryCache cache,
        IHttpClientFactory httpClientFactory,
        TimeProvider timeProvider,
        ILogger<SessionStore> logger)
    {
        _cache = cache;
        _httpClientFactory = httpClientFactory;
        _timeProvider = timeProvider;
        _logger = logger;
    }
    public const string HttpClientName = "gateway-auth";
    public const string SessionIdClaimType = "jl:sid";
    private const string AuthenticationType = "JoyleeSession";
    private static readonly TimeSpan RefreshBeforeExpiry = TimeSpan.FromMinutes(1);

    /// <summary>Kiểm tra token do API cấp có đủ định danh, tên và role hợp lệ để mở phiên.</summary>
    public static bool HasValidIdentity(SignInResponse response) => SessionTokens.From(response) is not null;

    /// <summary>Tạo phiên mới; trả về null nếu token không mang danh tính hợp lệ.</summary>
    public string? Create(SignInResponse response)
    {
        if (SessionTokens.From(response) is not { } tokens)
        {
            return null;
        }

        var sessionId = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        Save(sessionId, new Entry(tokens));
        return sessionId;
    }

    public bool Exists(string sessionId) => TryGet(sessionId) is not null;

    public ClaimsPrincipal? GetPrincipal(string sessionId) =>
        TryGet(sessionId) is { } entry ? CreatePrincipal(sessionId, entry.Tokens) : null;

    /// <summary>Thay token của phiên, ví dụ sau khi lên Author; claims đọc lại từ token mới.</summary>
    public bool Replace(string sessionId, SignInResponse response)
    {
        if (SessionTokens.From(response) is not { } tokens || TryGet(sessionId) is not { } entry)
        {
            return false;
        }

        entry.Tokens = tokens;
        Save(sessionId, entry);
        return true;
    }

    public void Remove(string sessionId)
    {
        if (TryGet(sessionId) is { } entry)
        {
            entry.Ended = true;
        }

        _cache.Remove(Key(sessionId));
    }

    /// <summary>
    /// Trả access token còn hạn, tự refresh khi sắp hết hạn hoặc khi <paramref name="forceRefresh"/>.
    /// Null khi phiên không còn (refresh token bị từ chối, đã đăng xuất hoặc hết hạn).
    /// </summary>
    public async Task<SessionAccessToken?> GetAccessTokenAsync(
        string sessionId,
        bool forceRefresh,
        CancellationToken cancellationToken)
    {
        if (TryGet(sessionId) is not { } entry)
        {
            return null;
        }

        var observed = entry.Tokens;
        if (!forceRefresh && IsFresh(observed))
        {
            return observed.ToAccessToken();
        }

        await entry.Gate.WaitAsync(cancellationToken);
        try
        {
            if (entry.Ended)
            {
                return null;
            }

            // Tab khác của cùng phiên có thể vừa refresh xong trong lúc chờ.
            if (!ReferenceEquals(entry.Tokens, observed))
            {
                return Usable(entry.Tokens);
            }

            var refreshed = await RefreshAsync(observed.RefreshToken);
            switch (refreshed)
            {
                case { Status: RefreshStatus.Succeeded, Tokens: { } tokens } when !entry.Ended:
                    entry.Tokens = tokens;
                    Save(sessionId, entry);
                    return tokens.ToAccessToken();
                case { Status: RefreshStatus.Unavailable }:
                    // Lỗi tạm thời: dùng tiếp token cũ nếu còn hạn, lần sau thử lại.
                    return Usable(entry.Tokens);
                default:
                    Remove(sessionId);
                    return null;
            }
        }
        finally
        {
            entry.Gate.Release();
        }
    }

    public Task<string> StoreAsync(AuthenticationTicket ticket)
    {
        var sessionId = ticket.Principal.FindFirstValue(SessionIdClaimType);
        if (sessionId is null || TryGet(sessionId) is not { } entry)
        {
            throw new InvalidOperationException("Sign in with a principal created by SessionStore.");
        }

        entry.Properties = ticket.Properties;
        entry.Scheme = ticket.AuthenticationScheme;
        return Task.FromResult(sessionId);
    }

    public Task RenewAsync(string key, AuthenticationTicket ticket)
    {
        if (TryGet(key) is { } entry)
        {
            entry.Properties = ticket.Properties;
        }

        return Task.CompletedTask;
    }

    // Dựng ticket từ token hiện tại để request sau thấy ngay role mới.
    public Task<AuthenticationTicket?> RetrieveAsync(string key) =>
        Task.FromResult(TryGet(key) is { Properties: { } properties } entry
            ? new AuthenticationTicket(CreatePrincipal(key, entry.Tokens), properties, entry.Scheme)
            : null);

    public Task RemoveAsync(string key)
    {
        Remove(key);
        return Task.CompletedTask;
    }

    private async Task<RefreshResult> RefreshAsync(string refreshToken)
    {
        try
        {
            var client = _httpClientFactory.CreateClient(HttpClientName);
            // Không dùng token hủy của caller: API đã xoay vòng refresh token thì phải nhận kết quả,
            // nếu không phiên sẽ mất vì token cũ bị coi là dùng lại.
            using var response = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken });
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.BadRequest)
            {
                return new RefreshResult(RefreshStatus.Rejected);
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Token refresh failed with status {StatusCode}.", (int)response.StatusCode);
                return new RefreshResult(RefreshStatus.Unavailable);
            }

            var data = await response.Content.ReadFromJsonAsync<SignInResponse>();
            return data is not null && SessionTokens.From(data) is { } tokens
                ? new RefreshResult(RefreshStatus.Succeeded, tokens)
                : new RefreshResult(RefreshStatus.Rejected);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(exception, "Could not reach the gateway to refresh the access token.");
            return new RefreshResult(RefreshStatus.Unavailable);
        }
    }

    private Entry? TryGet(string sessionId) =>
        _cache.TryGetValue(Key(sessionId), out Entry? entry) ? entry : null;

    private void Save(string sessionId, Entry entry) =>
        _cache.Set(Key(sessionId), entry, entry.Tokens.RefreshTokenExpiresAtUtc);

    private bool IsFresh(SessionTokens tokens) =>
        tokens.AccessTokenExpiresAtUtc - RefreshBeforeExpiry > _timeProvider.GetUtcNow();

    private SessionAccessToken? Usable(SessionTokens tokens) =>
        tokens.AccessTokenExpiresAtUtc > _timeProvider.GetUtcNow() ? tokens.ToAccessToken() : null;

    private static string Key(string sessionId) => "auth-session:" + sessionId;

    private static ClaimsPrincipal CreatePrincipal(string sessionId, SessionTokens tokens) =>
        new(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, tokens.UserId.ToString()),
                new Claim(ClaimTypes.Name, tokens.Username),
                new Claim(ClaimTypes.Role, tokens.Role),
                new Claim(SessionIdClaimType, sessionId)
            ],
            AuthenticationType,
            ClaimTypes.Name,
            ClaimTypes.Role));

    private sealed class Entry
    {
        public SessionTokens Tokens { get; set; }
        public AuthenticationProperties? Properties { get; set; }
        public string Scheme { get; set; } = CookieAuthenticationDefaults.AuthenticationScheme;
        public bool Ended { get; set; }
        public SemaphoreSlim Gate { get; } = new(1, 1);

        public Entry(SessionTokens tokens)
        {
            Tokens = tokens;
        }
    }

    private sealed record SessionTokens(
        string AccessToken,
        DateTimeOffset AccessTokenExpiresAtUtc,
        string RefreshToken,
        DateTimeOffset RefreshTokenExpiresAtUtc,
        Guid UserId,
        string Username,
        string Role)
    {
        public static SessionTokens? From(SignInResponse response)
        {
            var userId = JwtClaimReader.TryReadUserId(response.AccessToken);
            var username = JwtClaimReader.TryReadUsername(response.AccessToken);
            var role = JwtClaimReader.TryReadRole(response.AccessToken);
            return userId is null || string.IsNullOrWhiteSpace(username) || !UserRoles.IsKnown(role)
                ? null
                : new SessionTokens(
                    response.AccessToken,
                    response.ExpiresAtUtc,
                    response.RefreshToken,
                    response.RefreshTokenExpiresAtUtc,
                    userId.Value,
                    username,
                    role!);
        }

        public SessionAccessToken ToAccessToken() => new(AccessToken, AccessTokenExpiresAtUtc);
    }

    private enum RefreshStatus
    {
        Succeeded,
        Rejected,
        Unavailable
    }

    private sealed record RefreshResult(RefreshStatus Status, SessionTokens? Tokens = null);
}
