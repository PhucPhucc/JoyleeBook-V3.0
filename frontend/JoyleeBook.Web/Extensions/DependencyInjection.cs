using JoyleeBook.Web.Interfaces;
using JoyleeBook.Web.Services;
using JoyleeBook.Web.Services.Authentication;
using JoyleeBook.Web.Services.Common;
using JoyleeBook.Web.Localization;
using Microsoft.AspNetCore.Components.Server.Circuits;

namespace Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddWebProjectServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<IAppLocalizer, JsonTranslationCatalog>();
        var gatewayUrl = configuration["Gateway:BaseUrl"] ?? configuration["Gateway:PublicUrl"];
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

        services.AddScoped<ISeriesService, SeriesService>();
        services.AddScoped<IChapterService, ChapterService>();
        services.AddScoped<IRatingService, RatingService>();
        services.AddScoped<ICommentService, CommentService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IGenreService, GenreService>();
        services.AddScoped<ILibraryService, LibraryService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IMediaService, MediaService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<ISystemStatisticsService, SystemStatisticsService>();
        services.AddScoped<INotificationService, NotificationService>();

        return services;
    }
}
