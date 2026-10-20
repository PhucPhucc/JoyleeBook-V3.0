using JoyleeBook.Web.Interfaces;
using JoyleeBook.Web.Services;
using JoyleeBook.Web.Services.Authentication;
using JoyleeBook.Web.Services.Common;
using JoyleeBook.Web.Localization;

namespace Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddWebProjectServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<IAppLocalizer, JsonTranslationCatalog>();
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
