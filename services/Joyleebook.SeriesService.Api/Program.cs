using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using JoyleeBook.SeriesService.Api.Authentication;
using JoyleeBook.SeriesService.Api.Authorization;
using JoyleeBook.SeriesService.Api.Data;
using JoyleeBook.SeriesService.Api.HealthChecks;
using JoyleeBook.SeriesService.Api.Repositories;
using JoyleeBook.SeriesService.Api.Repositories.Interfaces;
using JoyleeBook.SeriesService.Api.Services;
using JoyleeBook.SeriesService.Api.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// Load appsettings.Local.json khi chạy local (ưu tiên nếu có)
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

var connectionString = builder.Configuration.GetConnectionString("Database");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Configure ConnectionStrings:Database using an environment variable or appsettings.Local.json in Development.");
}

// --- DI Registration ---
builder.Services.AddControllers();

// Xác thực dựa trên Header X-User-Id do Gateway chuyển tiếp
builder.Services.AddAuthentication(GatewayHeaderAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, GatewayHeaderAuthenticationHandler>(
        GatewayHeaderAuthenticationHandler.SchemeName, null);
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(SeriesAuthorization.AuthoringPolicy, policy => policy
        .RequireAuthenticatedUser()
        .RequireRole(SeriesAuthorization.AdminRole, SeriesAuthorization.AuthorRole));
});

// EF Core - SQL Server
builder.Services.AddDbContext<SeriesDbContext>(options =>
    options.UseSqlServer(connectionString));

// AutoMapper - scan profiles từ assembly hiện tại
builder.Services.AddAutoMapper(cfg => cfg.AddMaps(typeof(Program).Assembly));

// Repositories & Services
builder.Services.AddScoped<ISeriesRepository, SeriesRepository>();
builder.Services.AddScoped<ISeriesService, SeriesService>();
builder.Services.AddScoped<SeriesDataSeeder>();
builder.Services.AddScoped<ISeriesRepository, SeriesRepository>();
builder.Services.AddScoped<ISeriesService, SeriesService>();
builder.Services.AddScoped<IGenreRepository, GenreRepository>(); // <-- Thêm dòng này
builder.Services.AddScoped<IGenreService, GenreService>();       // <-- Thêm dòng này
builder.Services.AddScoped<SeriesDataSeeder>();

// HealthChecks
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);

// Swagger
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "JoyleeBook Series API",
        Version = "v1",
        Description = "API quản lý Series (bộ truyện) trong hệ thống JoyleeBook."
    });
    options.AddSecurityDefinition("GatewayUserId", new OpenApiSecurityScheme
    {
        Name = GatewayHeaderAuthenticationHandler.HeaderUserId,
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Description = "User Id (GUID) được Gateway chuyển tiếp sau khi xác thực."
    });
    options.AddSecurityDefinition("GatewayUserRole", new OpenApiSecurityScheme
    {
        Name = GatewayHeaderAuthenticationHandler.HeaderUserRole,
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Description = "Role của User (Admin, Author) được Gateway chuyển tiếp sau khi xác thực."
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "GatewayUserId"
                }
            },
            Array.Empty<string>()
        },
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "GatewayUserRole"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await using (var scope = app.Services.CreateAsyncScope())
    {
        var seeder = scope.ServiceProvider.GetRequiredService<SeriesDataSeeder>();
        await seeder.SeedAsync();
    }

    if (args.Contains("--seed-demo"))
    {
        return;
    }

    app.UseSwagger(options =>
        options.PreSerializeFilters.Add((document, _) =>
            document.Servers = [new OpenApiServer { Url = "/" }]));

    app.UseSwaggerUI(options =>
        options.SwaggerEndpoint("./v1/swagger.json", "JoyleeBook Series API v1"));
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });

app.Run();

public partial class Program { }
