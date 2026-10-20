using JoyleeBook.Public.Interfaces;
using JoyleeBook.Public.Services.Authentication;
using JoyleeBook.Public.Services.Common;
using JoyleeBook.Web.Shared.Http;
using Microsoft.AspNetCore.Components.Server.Circuits;

namespace Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddWebProjectServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var gatewayUrl = configuration["Gateway:BaseUrl"];
        var gatewayAddress = new Uri(string.IsNullOrWhiteSpace(gatewayUrl) ? "http://localhost:5081" : gatewayUrl);
        services.AddScoped(_ => new HttpClient { BaseAddress = gatewayAddress });
        services.AddHttpClient(AuthRefreshCoordinator.HttpClientName, client =>
        {
            client.BaseAddress = gatewayAddress;
            client.Timeout = TimeSpan.FromSeconds(15);
        });

        services.AddMemoryCache();
        services.AddHttpContextAccessor();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<AuthTicketStore>();
        services.AddSingleton<AuthRefreshCoordinator>();
        services.AddScoped<IApiClient, ApiClient>();
        services.AddScoped<CookieAuthSessionStore>();
        services.AddScoped<IAuthSessionStore>(sp => sp.GetRequiredService<CookieAuthSessionStore>());
        services.AddScoped<CircuitHandler, AuthSessionCircuitHandler>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<IAccountSessionMonitor, AccountSessionMonitor>();

        services.AddJoyleeClients();

        return services;
    }
}
