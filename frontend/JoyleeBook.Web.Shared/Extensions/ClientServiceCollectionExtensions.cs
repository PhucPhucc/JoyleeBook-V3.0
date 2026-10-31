using JoyleeBook.Web.Shared.Clients;
using JoyleeBook.Web.Shared.Clients.Interfaces;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>Đăng ký các client gọi API qua Gateway. App phải đăng ký <c>IApiClient</c>.</summary>
public static class ClientServiceCollectionExtensions
{
    public static IServiceCollection AddJoyleeClients(this IServiceCollection services)
    {
        services.AddScoped<ISeriesClient, SeriesClient>();
        services.AddScoped<IChapterClient, ChapterClient>();
        services.AddScoped<IRatingClient, RatingClient>();
        services.AddScoped<ICommentClient, CommentClient>();
        services.AddScoped<IReportClient, ReportClient>();
        services.AddScoped<IGenreClient, GenreClient>();
        services.AddScoped<ILibraryClient, LibraryClient>();
        services.AddScoped<IUserClient, UserClient>();
        services.AddScoped<IMediaClient, MediaClient>();
        services.AddScoped<IProfileClient, ProfileClient>();
        services.AddScoped<IPasswordResetClient, PasswordResetClient>();
        services.AddScoped<ISystemStatisticsClient, SystemStatisticsClient>();
        services.AddScoped<INotificationClient, NotificationClient>();
        services.AddScoped<IPaymentClient, PaymentClient>();
        services.AddScoped<IExportClient, ExportClient>();
        services.AddScoped<IAnalyticsClient, AnalyticsClient>();

        return services;
    }
}
