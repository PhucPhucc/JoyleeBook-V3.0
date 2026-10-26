using JoyleeBook.Web.Shared.Auth;

var builder = WebApplication.CreateBuilder(args);

// Thêm các service của Blazor Server
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// MudBlazor, theme và đa ngôn ngữ dùng chung với app Public
builder.Services.AddJoyleeWebShared(builder.Configuration);

// Client gọi API qua Gateway và đăng nhập bằng cookie + phiên phía server.
// Tên cookie khác app Public vì cookie không phân biệt port trên cùng host.
builder.Services.AddJoyleeGateway(builder.Configuration);
builder.Services.AddJoyleeAuthentication(
    cookieName: "JoyleeBook.Admin.Session",
    loginPath: "/login",
    accessDeniedPath: "/access-denied");

var app = builder.Build();

app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    // Giữ một host cho cookie: 127.0.0.1 và localhost là hai site khác nhau với trình duyệt.
    app.Use(async (context, next) =>
    {
        if (context.Request.Host.Host == "127.0.0.1"
            && context.Request.Host.Port == 5082)
        {
            var redirect = new UriBuilder(context.Request.Scheme, "localhost", 5082)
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

// Endpoint health check cho Docker Compose
app.MapGet("/health/live", () => Results.Ok(new { status = "Healthy" }));
app.MapCultureEndpoint(fallbackUrl: "/");

app.MapAccountEndpoints(loginPath: "/login");

// Map các components của Blazor với App làm Root Component
app.MapRazorComponents<JoyleeBook.Admin.Components.App>()
    .AddInteractiveServerRenderMode();

app.Run();
