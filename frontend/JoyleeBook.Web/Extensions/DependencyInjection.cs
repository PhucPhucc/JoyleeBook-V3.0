using JoyleeBook.Web.Services;

namespace Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddWebProjectServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Đọc cấu hình Gateway URL từ appsettings.json
        var gatewayUrl = configuration["Gateway:PublicUrl"];

        // Thêm HttpClient và cấu hình BaseAddress mặc định trỏ về Gateway
        services.AddScoped(sp => new HttpClient 
        { 
            BaseAddress = new Uri(gatewayUrl ?? "http://localhost:5081") 
        });

        // Đăng ký ApiClient chung
        services.AddScoped<JoyleeBook.Web.Services.Common.IApiClient, JoyleeBook.Web.Services.Common.ApiClient>();

        // Đăng ký các Dependency Injection (DI) cho các Services nghiệp vụ
        services.AddScoped<JoyleeBook.Web.Interfaces.IReadingBookService, JoyleeBook.Web.Services.ReadingBookService>();
        services.AddScoped<ChapterService>();
        services.AddScoped<CategoryService>();
        services.AddScoped<UserService>();

        return services;
    }
}
