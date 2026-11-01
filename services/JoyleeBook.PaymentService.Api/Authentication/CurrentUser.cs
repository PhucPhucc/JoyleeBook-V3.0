using System.Security.Claims;

namespace JoyleeBook.PaymentService.Api.Authentication;

public readonly record struct CurrentUser(Guid Id, string Role, string UserName)
{
    public static bool TryCreate(ClaimsPrincipal principal, out CurrentUser user)
    {
        user = default;
        var idClaim = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var role = principal.FindFirstValue(ClaimTypes.Role);
        var name = principal.FindFirstValue(ClaimTypes.Name);

        if (string.IsNullOrWhiteSpace(idClaim) || !Guid.TryParse(idClaim, out var id) || id == Guid.Empty
            || string.IsNullOrWhiteSpace(role) || string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        user = new CurrentUser(id, role, name);
        return true;
    }
}
