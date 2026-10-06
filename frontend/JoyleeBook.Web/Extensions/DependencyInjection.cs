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
        services.AddScoped(sp =>
        {
            var config = sp.GetRequiredService<IConfiguration>();
            var gatewayUrl = config["Gateway:BaseUrl"] ?? config["Gateway:PublicUrl"];
            return new HttpClient
            {
                BaseAddress = new Uri(string.IsNullOrWhiteSpace(gatewayUrl) ? "http://localhost:5081" : gatewayUrl)
            };
        });

        services.AddScoped<IApiClient, ApiClient>();
        services.AddScoped<IAuthSessionStore, BrowserAuthSessionStore>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();

        services.AddScoped<IReadingBookService, ReadingBookService>();
        services.AddScoped<ISeriesService, SeriesService>();
        services.AddScoped<IChapterService, ChapterService>();
        services.AddScoped<ILibraryService, LibraryService>();
        services.AddScoped<CategoryService>();
        services.AddScoped<UserService>();

        return services;
    }
}
