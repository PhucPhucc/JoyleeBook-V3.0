namespace JoyleeBook.Authentication.Api.Hubs;

public interface IAccountClient
{
    Task ForceLogout(string reason);
}

public static class ForceLogoutReasons
{
    public const string Banned = "banned";
    public const string Deleted = "deleted";
    public const string RoleChanged = "role-changed";
}
