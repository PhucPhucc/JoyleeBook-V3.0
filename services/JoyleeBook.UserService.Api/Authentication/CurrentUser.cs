using System.Security.Claims;

namespace JoyleeBook.UserService.Api.Authentication;

/// <summary>
/// Danh tính người gọi do Gateway chuyển tiếp sau khi xác thực JWT.
/// </summary>
public sealed record CurrentUser(Guid Id, string Username, string Role)
{
    public static bool TryCreate(ClaimsPrincipal principal, out CurrentUser currentUser)
    {
        currentUser = null!;
        var username = principal.FindFirstValue(ClaimTypes.Name);
        var role = principal.FindFirstValue(ClaimTypes.Role);
        if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            || userId == Guid.Empty
            || string.IsNullOrWhiteSpace(username)
            || string.IsNullOrWhiteSpace(role))
            return false;

        currentUser = new CurrentUser(userId, username.Trim(), role);
        return true;
    }
}
