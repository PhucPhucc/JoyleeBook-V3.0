using JoyleeBook.Web.Shared.Auth;
using JoyleeBook.Web.Shared.Configuration;
using JoyleeBook.Web.Shared.Http;
using JoyleeBook.Web.Shared.Notifications;
using JoyleeBook.Web.Shared.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Microsoft.Extensions.DependencyInjection;

public static class AuthServiceCollectionExtensions
{
    /// <summary>HttpClient tới Gateway (<c>Gateway:BaseUrl</c>), <c>IApiClient</c> và các client API.</summary>
    public static IServiceCollection AddJoyleeGateway(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<GatewayOptions>(configuration.GetSection(GatewayOptions.SectionName));
        services.AddHttpClient<IApiClient, ApiClient>(ConfigureGatewayClient);
        services.AddHttpClient(SessionStore.HttpClientName, (provider, client) =>
        {
            ConfigureGatewayClient(provider, client);
            client.Timeout = TimeSpan.FromSeconds(15);
        });
        services.AddJoyleeClients();
        services.TryAddSingleton(TimeProvider.System);
        // Lượt đọc/click được gom theo circuit rồi gửi nền tới Analytics.
        services.AddScoped<IInteractionTracker, InteractionTracker>();

        return services;
    }

    /// <summary>
    /// Cookie authentication với phiên lưu phía server (xem <see cref="SessionStore"/>). Mỗi app dùng tên cookie
    /// riêng vì cookie không phân biệt port trên cùng host.
    /// </summary>
    public static IServiceCollection AddJoyleeAuthentication(
        this IServiceCollection services,
        string cookieName,
        string loginPath,
        string accessDeniedPath)
    {
        services.AddMemoryCache();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<SessionStore>();
        services.AddSingleton<LoginCodeStore>();
        services.AddScoped<JoyleeAuthenticationStateProvider>();
        services.AddScoped<AuthenticationStateProvider>(provider =>
            provider.GetRequiredService<JoyleeAuthenticationStateProvider>());
        services.AddScoped<UserSession>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<IAccountSessionMonitor, AccountSessionMonitor>();
        services.AddScoped<INotificationRealtimeMonitor, NotificationRealtimeMonitor>();
        services.AddCascadingAuthenticationState();
        services.AddAuthorization(AuthorizationPolicies.Configure);

        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = cookieName;
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.LoginPath = loginPath;
                options.AccessDeniedPath = accessDeniedPath;
                options.ReturnUrlParameter = "returnUrl";
                options.SlidingExpiration = false;
            });
        services.AddOptions<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme)
            .Configure<SessionStore>((options, store) => options.SessionStore = store);

        // Reverse proxy (Caddy) kết thúc TLS rồi gọi frontend bằng HTTP; chỉ đọc X-Forwarded-Proto để cookie
        // có cờ Secure. Client giả mạo header chỉ khiến cookie của chính trình duyệt đó chặt hơn.
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedProto;
            options.KnownNetworks.Clear();
            options.KnownProxies.Clear();
        });

        return services;
    }

    private static void ConfigureGatewayClient(IServiceProvider provider, HttpClient client) =>
        client.BaseAddress = provider.GetRequiredService<IOptions<GatewayOptions>>().Value.BaseUrl;
}
