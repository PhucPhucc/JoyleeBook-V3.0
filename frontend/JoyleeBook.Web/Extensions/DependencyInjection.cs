using JoyleeBook.Web.Services;

namespace Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddWebProjectServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Thêm HttpClient và cấu hình BaseAddress mặc định trỏ về Gateway (http://localhost:5081)
        services.AddScoped(sp =>
        {
            var config = sp.GetRequiredService<IConfiguration>();
            var gatewayUrl = config["Gateway:PublicUrl"];
            return new HttpClient
            {
                BaseAddress = new Uri(string.IsNullOrWhiteSpace(gatewayUrl) ? "http://localhost:5081" : gatewayUrl)
            };
        });

        // Đăng ký ApiClient chung
        services.AddScoped<JoyleeBook.Web.Services.Common.IApiClient, JoyleeBook.Web.Services.Common.ApiClient>();

        // Đăng ký các Dependency Injection (DI) cho các Services nghiệp vụ
        services.AddScoped<JoyleeBook.Web.Interfaces.IReadingBookService, JoyleeBook.Web.Services.ReadingBookService>();
        services.AddScoped<JoyleeBook.Web.Interfaces.ISeriesService, JoyleeBook.Web.Services.SeriesService>();
        services.AddScoped<ChapterService>();
        services.AddScoped<CategoryService>();
        services.AddScoped<UserService>();

        return services;
    }
}
