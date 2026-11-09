using System.Collections.Concurrent;
using System.Security.Cryptography;
using JoyleeBook.Web.Shared.Models.Authentication;
using Microsoft.AspNetCore.WebUtilities;

namespace JoyleeBook.Web.Shared.Auth;

/// <summary>
/// Circuit không ghi được cookie nên đăng nhập đi qua mã ngẫu nhiên, dùng một lần, sống 30 giây:
/// circuit gửi token cho mã rồi chuyển trang tới <c>/account/complete</c> để HTTP request đó ghi cookie.
/// Mã nằm trong bộ nhớ nên mỗi app chỉ chạy một instance.
/// </summary>
public sealed class LoginCodeStore
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(30);
    private readonly ConcurrentDictionary<string, Entry> _entries = new();
    private readonly TimeProvider _timeProvider;

    public LoginCodeStore(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    public string Issue(SignInResponse response)
    {
        RemoveExpired();
        var code = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        _entries[code] = new Entry(response, _timeProvider.GetUtcNow().Add(Lifetime));
        return code;
    }

    public SignInResponse? Redeem(string? code) =>
        !string.IsNullOrEmpty(code)
        && _entries.TryRemove(code, out var entry)
        && entry.ExpiresAtUtc > _timeProvider.GetUtcNow()
            ? entry.Response
            : null;

    private void RemoveExpired()
    {
        var now = _timeProvider.GetUtcNow();
        foreach (var (code, entry) in _entries)
        {
            if (entry.ExpiresAtUtc <= now)
            {
                _entries.TryRemove(code, out _);
            }
        }
    }

    private sealed record Entry(SignInResponse Response, DateTimeOffset ExpiresAtUtc);
}
