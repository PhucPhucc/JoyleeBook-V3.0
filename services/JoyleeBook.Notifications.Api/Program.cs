using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using JoyleeBook.Notifications.Api.Data;
using JoyleeBook.Notifications.Api.HealthChecks;
using JoyleeBook.Notifications.Api.Authentication;
using JoyleeBook.Notifications.Api.Authorization;
using JoyleeBook.Notifications.Api.Hubs;
using JoyleeBook.Notifications.Api.Repositories;
using JoyleeBook.Notifications.Api.Repositories.Interfaces;
using JoyleeBook.Notifications.Api.Services;
using JoyleeBook.Notifications.Api.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);
if (builder.Environment.IsDevelopment())
{
    builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);
    builder.Configuration.AddEnvironmentVariables();
}

var connectionString = builder.Configuration.GetConnectionString("Database");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Configure ConnectionStrings:Database using an environment variable or appsettings.Local.json in Development.");
}

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddSignalR();
builder.Services.AddOptions<GatewayTrustOptions>()
    .Bind(builder.Configuration.GetSection(GatewayTrustOptions.SectionName))
    .Validate(options => !string.IsNullOrWhiteSpace(options.Key) && Encoding.UTF8.GetByteCount(options.Key) >= 32,
        "Configure GatewayTrust:Key with at least 32 UTF-8 bytes using local configuration or an environment variable.")
    .ValidateOnStart();
builder.Services.AddAuthentication(GatewayHeaderAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, GatewayHeaderAuthenticationHandler>(
        GatewayHeaderAuthenticationHandler.SchemeName, null)
    .AddScheme<AuthenticationSchemeOptions, ServiceKeyAuthenticationHandler>(
        ServiceKeyAuthenticationHandler.SchemeName, null);
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(
        NotificationAuthorization.SendPolicy,
        policy => policy.RequireAuthenticatedUser().RequireRole(NotificationAuthorization.AdminRole));
    // Service nội bộ (vd Community sau khi xử lý báo cáo) tạo thông báo mà không cần danh tính người dùng.
    options.AddPolicy(
        NotificationAuthorization.InternalCreatePolicy,
        policy => policy
            .AddAuthenticationSchemes(ServiceKeyAuthenticationHandler.SchemeName)
            .RequireAuthenticatedUser()
            .RequireRole(NotificationAuthorization.ServiceRole));
});
builder.Services.AddDbContext<NotificationDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<NotificationDataSeeder>();
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "JoyleeBook Notification API", Version = "v1" });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Access token được Gateway xác thực. Gọi Swagger qua Gateway."
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});
var app = builder.Build();
app.UseExceptionHandler();
if (app.Environment.IsDevelopment())
{
    await using (var scope = app.Services.CreateAsyncScope())
    {
        var seeder = scope.ServiceProvider.GetRequiredService<NotificationDataSeeder>();
        await seeder.SeedAsync();
    }

    app.UseSwagger(options => options.PreSerializeFilters.Add((document, _) => document.Servers = [new OpenApiServer { Url = "/" }]));
    app.UseSwaggerUI(options => options.SwaggerEndpoint("./v1/swagger.json", "JoyleeBook Notification API v1"));
}
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<NotificationHub>(NotificationHub.Path);
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });
app.Run();
public partial class Program { }
