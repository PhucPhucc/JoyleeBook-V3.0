namespace JoyleeBook.Authentication.Api.Services.Interfaces;

public interface IAccountSessionNotifier
{
    Task ForceLogoutAsync(Guid userAccountId, string reason);
}
