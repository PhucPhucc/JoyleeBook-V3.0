using JoyleeBook.Public.Services;
using MudBlazor.Services;
using Microsoft.AspNetCore.Localization;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

// Thêm các service của Blazor Server
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Thêm MudBlazor Services
builder.Services.AddMudServices();
builder.Services.AddScoped<ThemeState>();
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    var supportedCultures = new[] { new CultureInfo("vi"), new CultureInfo("en") };
    options.DefaultRequestCulture = new RequestCulture("vi");
    options.SupportedCultures = supportedCultures;
    options.SupportedUICultures = supportedCultures;
    options.RequestCultureProviders =
    [
        new CookieRequestCultureProvider(),
        new AcceptLanguageHeaderRequestCultureProvider()
    ];
});

// Đăng ký toàn bộ Services (HttpClient, Custom Services) từ file DependencyInjection.cs
builder.Services.AddWebProjectServices(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.Use(async (context, next) =>
    {
        if (context.Request.Host.Host == "127.0.0.1"
            && context.Request.Host.Port == 5080)
        {
            var redirect = new UriBuilder(context.Request.Scheme, "localhost", 5080)
            {
                Path = $"{context.Request.PathBase}{context.Request.Path}",
                Query = context.Request.QueryString.Value?.TrimStart('?') ?? string.Empty
            };
            context.Response.Redirect(redirect.Uri.ToString());
            return;
        }

        await next();
    });
}

// Cấu hình pipeline HTTP request.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRequestLocalization();
app.UseAntiforgery(); // Bắt buộc cho Blazor trong .NET 8

// Giữ lại endpoint health check cho Docker Compose
app.MapGet("/health/live", () => Results.Ok(new { status = "Healthy" }));
app.MapGet("/set-culture", (string? culture, string? returnUrl, HttpResponse response) =>
{
    var selectedCulture = culture is "vi" or "en" ? culture : "vi";
    response.Cookies.Append(
        CookieRequestCultureProvider.DefaultCookieName,
        CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(selectedCulture)),
        new CookieOptions { IsEssential = true, SameSite = SameSiteMode.Lax, Path = "/" });
    return Results.LocalRedirect(IsLocalReturnUrl(returnUrl) ? returnUrl! : "/series");
});

// Cùng điều kiện với LocalRedirect: chặn "//", "/\" và ký tự điều khiển để không ném lỗi 500.
static bool IsLocalReturnUrl(string? url) =>
    url is { Length: > 0 }
    && url[0] == '/'
    && (url.Length == 1 || (url[1] != '/' && url[1] != '\\'))
    && !url.Any(char.IsControl);

app.MapAuthSessionEndpoints();

// Map các components của Blazor với App làm Root Component
app.MapRazorComponents<JoyleeBook.Public.App>()
    .AddInteractiveServerRenderMode();

app.Run();
