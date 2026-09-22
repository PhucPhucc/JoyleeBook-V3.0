using JoyleeBook.Web.Interfaces;
using JoyleeBook.Web.Services;
using JoyleeBook.Web.Services.Authentication;
using JoyleeBook.Web.Services.Common;

namespace Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddWebProjectServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var gatewayUrl = configuration["Gateway:PublicUrl"];

        services.AddScoped(_ => new HttpClient
        {
            BaseAddress = new Uri(gatewayUrl ?? "http://localhost:5081")
        });

        services.AddScoped<IApiClient, ApiClient>();
        services.AddScoped<IAuthSessionStore, BrowserAuthSessionStore>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();

        services.AddScoped<IReadingBookService, ReadingBookService>();
        services.AddScoped<ChapterService>();
        services.AddScoped<CategoryService>();
        services.AddScoped<UserService>();

        return services;
    }
}
