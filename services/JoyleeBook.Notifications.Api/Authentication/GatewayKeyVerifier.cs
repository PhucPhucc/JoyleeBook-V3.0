using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Primitives;

namespace JoyleeBook.Notifications.Api.Authentication;

public static class GatewayKeyVerifier
{
    public const string HeaderGatewayKey = "X-Gateway-Key";

    // So sánh hash SHA-256 với thời gian cố định để không lộ độ dài hay nội dung khóa qua timing.
    public static bool IsValid(string? expectedKey, StringValues providedKeys) =>
        !string.IsNullOrWhiteSpace(expectedKey) && Encoding.UTF8.GetByteCount(expectedKey) >= 32
        && providedKeys.Count == 1 && !string.IsNullOrWhiteSpace(providedKeys[0])
        && CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(expectedKey)),
            SHA256.HashData(Encoding.UTF8.GetBytes(providedKeys[0]!)));
}
