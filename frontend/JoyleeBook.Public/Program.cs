using JoyleeBook.Web.Shared.Auth;

var builder = WebApplication.CreateBuilder(args);

// Thêm các service của Blazor Server
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// MudBlazor, theme và đa ngôn ngữ dùng chung với các app frontend khác
builder.Services.AddJoyleeWebShared(builder.Configuration);

// Client gọi API qua Gateway và đăng nhập bằng cookie + phiên phía server
builder.Services.AddJoyleeGateway(builder.Configuration);
builder.Services.AddJoyleeAuthentication(
    cookieName: "JoyleeBook.Public.Session",
    loginPath: "/login",
    accessDeniedPath: "/access-denied");

// Danh sách Series công khai kèm đánh giá và số chương, dùng chung cho trang chủ và /series
builder.Services.AddScoped<JoyleeBook.Public.Services.SeriesCatalog>();

var app = builder.Build();

app.UseForwardedHeaders();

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
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery(); // Bắt buộc cho Blazor trong .NET 8

// Giữ lại endpoint health check cho Docker Compose
app.MapGet("/health/live", () => Results.Ok(new { status = "Healthy" }));
app.MapCultureEndpoint(fallbackUrl: "/series");

app.MapAccountEndpoints(loginPath: "/login");

// Map các components của Blazor với App làm Root Component
app.MapRazorComponents<JoyleeBook.Public.Components.App>()
    .AddInteractiveServerRenderMode();

app.Run();
