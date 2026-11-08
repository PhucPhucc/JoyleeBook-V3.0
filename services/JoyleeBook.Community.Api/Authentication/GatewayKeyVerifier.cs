using System.Security.Cryptography;
using System.Text;

namespace JoyleeBook.Community.Api.Authentication;

// Endpoint nội bộ không có X-User-* nên tự xác minh khóa dịch vụ thay vì dùng scheme TrustedGateway.
public static class GatewayKeyVerifier
{
    public static bool IsValid(HttpRequest request, GatewayTrustOptions trustOptions)
    {
        var expectedKey = trustOptions.Key;
        if (string.IsNullOrWhiteSpace(expectedKey) || Encoding.UTF8.GetByteCount(expectedKey) < 32)
        {
            return false;
        }

        if (!request.Headers.TryGetValue(GatewayHeaderAuthenticationHandler.HeaderGatewayKey, out var keys)
            || keys.Count != 1
            || string.IsNullOrWhiteSpace(keys[0]))
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(expectedKey)),
            SHA256.HashData(Encoding.UTF8.GetBytes(keys[0]!)));
    }
}
