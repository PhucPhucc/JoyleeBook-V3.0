using JoyleeBook.Web.Shared.Models.Authentication;
using Microsoft.AspNetCore.Authorization;

namespace JoyleeBook.Web.Shared.Auth;

/// <summary>
/// Policy chặn trang ở frontend. Chỉ để ẩn/chặn giao diện; quyền thật do Gateway và API quyết định.
/// </summary>
public static class AuthorizationPolicies
{
    public const string CanManageSeries = nameof(CanManageSeries);
    public const string CanModerate = nameof(CanModerate);
    public const string CanManageUsers = nameof(CanManageUsers);

    public static void Configure(AuthorizationOptions options)
    {
        options.AddPolicy(CanManageSeries, policy => policy.RequireRole(UserRoles.Admin, UserRoles.Author));
        options.AddPolicy(CanModerate, policy => policy.RequireRole(UserRoles.Admin, UserRoles.Censor));
        options.AddPolicy(CanManageUsers, policy => policy.RequireRole(UserRoles.Admin));
    }
}
