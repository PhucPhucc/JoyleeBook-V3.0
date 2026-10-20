using System.Text;
using System.Text.Json;

namespace JoyleeBook.Public.Services.Authentication;

internal static class JwtClaimReader
{
    private const string RoleClaimType = "http://schemas.microsoft.com/ws/2008/06/identity/claims/role";
    private const string NameClaimType = "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name";

    public static Guid? TryReadUserId(string accessToken)
    {
        if (!TryReadPayload(accessToken, out var document))
        {
            return null;
        }

        using (document)
        {
            return document.RootElement.TryGetProperty("sub", out var subject)
                && Guid.TryParse(subject.GetString(), out var userId)
                    ? userId
                    : null;
        }
    }

    public static string? TryReadRole(string accessToken)
    {
        if (!TryReadPayload(accessToken, out var document))
        {
            return null;
        }

        using (document)
        {
            if (document.RootElement.TryGetProperty(RoleClaimType, out var role)
                || document.RootElement.TryGetProperty("role", out role))
            {
                return role.GetString();
            }

            return null;
        }
    }

    public static string? TryReadUsername(string accessToken)
    {
        if (!TryReadPayload(accessToken, out var document))
        {
            return null;
        }

        using (document)
        {
            if (document.RootElement.TryGetProperty("unique_name", out var username)
                || document.RootElement.TryGetProperty(NameClaimType, out username))
            {
                return username.GetString();
            }

            return null;
        }
    }

    public static DateTimeOffset? TryReadExpiresAt(string accessToken)
    {
        if (!TryReadPayload(accessToken, out var document))
        {
            return null;
        }

        using (document)
        {
            return document.RootElement.TryGetProperty("exp", out var expires)
                && expires.ValueKind == JsonValueKind.Number
                && expires.TryGetInt64(out var unixSeconds)
                    ? DateTimeOffset.FromUnixTimeSeconds(unixSeconds)
                    : null;
        }
    }

    private static bool TryReadPayload(string accessToken, out JsonDocument document)
    {
        document = null!;
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return false;
        }

        var segments = accessToken.Split('.');
        if (segments.Length != 3)
        {
            return false;
        }

        try
        {
            var payload = segments[1].Replace('-', '+').Replace('_', '/');
            payload = payload.PadRight(payload.Length + ((4 - payload.Length % 4) % 4), '=');
            document = JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(payload)));
            return true;
        }
        catch (Exception exception) when (exception is FormatException or JsonException)
        {
            return false;
        }
    }
}
