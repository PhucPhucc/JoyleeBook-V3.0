using JoyleeBook.Web.Services;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);

// Thêm các service của Blazor Server
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Thêm MudBlazor Services
builder.Services.AddMudServices();
builder.Services.AddScoped<ThemeState>();

// Đăng ký toàn bộ Services (HttpClient, Custom Services) từ file DependencyInjection.cs
builder.Services.AddWebProjectServices(builder.Configuration);

var app = builder.Build();

// Cấu hình pipeline HTTP request.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStaticFiles();
app.UseAntiforgery(); // Bắt buộc cho Blazor trong .NET 8

// Giữ lại endpoint health check cho Docker Compose
app.MapGet("/health/live", () => Results.Ok(new { status = "Healthy" }));

// Map các components của Blazor với App làm Root Component
app.MapRazorComponents<JoyleeBook.Web.App>()
    .AddInteractiveServerRenderMode();

app.Run();
