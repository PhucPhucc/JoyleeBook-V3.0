using System.Globalization;
using JoyleeBook.Web.Shared.Configuration;
using JoyleeBook.Web.Shared.Http;
using JoyleeBook.Web.Shared.Localization;
using JoyleeBook.Web.Shared.Theme;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using MudBlazor.Services;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>Đăng ký và endpoint mà mọi app frontend đều cần: MudBlazor, theme, đa ngôn ngữ và link giữa các app.</summary>
public static class WebSharedExtensions
{
    private static readonly CultureInfo[] SupportedCultures = [new("vi"), new("en")];

    public static IServiceCollection AddJoyleeWebShared(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<AppLinksOptions>(configuration.GetSection(AppLinksOptions.SectionName));
        services.AddScoped<IAppLinks, AppLinks>();
        services.AddMudServices();
        services.AddScoped<ThemeState>();
        services.AddSingleton<IAppLocalizer, JsonTranslationCatalog>();
        services.AddSingleton<JoyleeBook.Web.Shared.Services.IContentInspectionService, JoyleeBook.Web.Shared.Services.ContentInspectionService>();
        services.Configure<RequestLocalizationOptions>(options =>
        {
            options.DefaultRequestCulture = new RequestCulture("vi");
            options.SupportedCultures = SupportedCultures;
            options.SupportedUICultures = SupportedCultures;
            options.RequestCultureProviders =
            [
                new CookieRequestCultureProvider(),
                new AcceptLanguageHeaderRequestCultureProvider()
            ];
        });

        return services;
    }

    /// <summary>Endpoint mà <c>LanguagePicker</c> gọi để ghi cookie ngôn ngữ rồi quay lại trang cũ.</summary>
    public static IEndpointRouteBuilder MapCultureEndpoint(this IEndpointRouteBuilder endpoints, string fallbackUrl)
    {
        endpoints.MapGet("/set-culture", (string? culture, string? returnUrl, HttpResponse response) =>
        {
            var selectedCulture = culture is "vi" or "en" ? culture : "vi";
            response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(selectedCulture)),
                new CookieOptions { IsEssential = true, SameSite = SameSiteMode.Lax, Path = "/" });
            return Results.LocalRedirect(LocalUrl.OrDefault(returnUrl, fallbackUrl));
        });

        return endpoints;
    }
}
