using System.Collections.Concurrent;
using System.Security.Cryptography;
using JoyleeBook.Web.Shared.Models.Authentication;
using Microsoft.AspNetCore.WebUtilities;

namespace JoyleeBook.Public.Services.Authentication;

/// <summary>
/// Chuyển token giữa circuit và endpoint cookie bằng ticket ngẫu nhiên, dùng một lần, sống một phút,
/// để token không bao giờ đi qua JavaScript. Ticket nằm trong bộ nhớ nên frontend chỉ chạy một instance.
/// </summary>
public sealed class AuthTicketStore(TimeProvider timeProvider)
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(1);
    private readonly ConcurrentDictionary<string, Entry> _entries = new();

    /// <summary>Circuit → endpoint: ticket để endpoint ghi cookie cho token vừa được API cấp.</summary>
    public string Issue(SignInResponse response) => Add(new Entry(TicketPurpose.Cookie, response, ExpiresAt()));

    public SignInResponse? Redeem(string? ticket) => Take(ticket, TicketPurpose.Cookie);

    /// <summary>Endpoint → circuit: circuit giữ chỗ trước, endpoint điền kết quả refresh, circuit lấy ra.</summary>
    public string Reserve() => Add(new Entry(TicketPurpose.Circuit, null, ExpiresAt()));

    public bool Fulfill(string? ticket, SignInResponse response) =>
        ticket is not null
        && _entries.TryGetValue(ticket, out var entry)
        && entry is { Purpose: TicketPurpose.Circuit, Response: null }
        && entry.ExpiresAtUtc > timeProvider.GetUtcNow()
        && _entries.TryUpdate(ticket, entry with { Response = response }, entry);

    public SignInResponse? Collect(string ticket) => Take(ticket, TicketPurpose.Circuit);

    private string Add(Entry entry)
    {
        RemoveExpired();
        var ticket = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        _entries[ticket] = entry;
        return ticket;
    }

    private SignInResponse? Take(string? ticket, TicketPurpose purpose)
    {
        if (string.IsNullOrEmpty(ticket)
            || !_entries.TryGetValue(ticket, out var entry)
            || entry.Purpose != purpose
            || !_entries.TryRemove(new KeyValuePair<string, Entry>(ticket, entry)))
        {
            return null;
        }

        return entry.ExpiresAtUtc > timeProvider.GetUtcNow() ? entry.Response : null;
    }

    private void RemoveExpired()
    {
        var now = timeProvider.GetUtcNow();
        foreach (var (ticket, entry) in _entries)
        {
            if (entry.ExpiresAtUtc <= now)
            {
                _entries.TryRemove(ticket, out _);
            }
        }
    }

    private DateTimeOffset ExpiresAt() => timeProvider.GetUtcNow().Add(Lifetime);

    private enum TicketPurpose
    {
        Cookie,
        Circuit
    }

    private sealed record Entry(TicketPurpose Purpose, SignInResponse? Response, DateTimeOffset ExpiresAtUtc);
}
