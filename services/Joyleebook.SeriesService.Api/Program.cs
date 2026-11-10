using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using JoyleeBook.SeriesService.Api.Authentication;
using JoyleeBook.SeriesService.Api.Authorization;
using JoyleeBook.SeriesService.Api.Data;
using JoyleeBook.SeriesService.Api.HealthChecks;
using JoyleeBook.SeriesService.Api.Options;
using JoyleeBook.SeriesService.Api.Repositories;
using JoyleeBook.SeriesService.Api.Repositories.Interfaces;
using JoyleeBook.SeriesService.Api.Services;
using JoyleeBook.SeriesService.Api.Services.Community;
using JoyleeBook.SeriesService.Api.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// Load appsettings.Local.json khi chạy local (ưu tiên biến môi trường phía sau)
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);
builder.Configuration.AddEnvironmentVariables();

var connectionString = builder.Configuration.GetConnectionString("Database");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Configure ConnectionStrings:Database using an environment variable or appsettings.Local.json in Development.");
}

// --- DI Registration ---
builder.Services.AddControllers();

// Xác thực dựa trên X-User-* do Gateway chuyển tiếp, chỉ tin khi X-Gateway-Key khớp GatewayTrust:Key
builder.Services.AddOptions<GatewayTrustOptions>()
    .Bind(builder.Configuration.GetSection(GatewayTrustOptions.SectionName))
    .Validate(options => !string.IsNullOrWhiteSpace(options.Key) && Encoding.UTF8.GetByteCount(options.Key) >= 32,
        "Configure GatewayTrust:Key with at least 32 UTF-8 bytes using local configuration or an environment variable.")
    .ValidateOnStart();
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

// Cấu hình AI Embedding & Vector DB (US-63)
builder.Services.Configure<VectorSearchOptions>(
    builder.Configuration.GetSection(VectorSearchOptions.SectionName));
builder.Services.Configure<GeminiEmbeddingOptions>(
    builder.Configuration.GetSection(GeminiEmbeddingOptions.SectionName));

// Repositories & Services
builder.Services.AddScoped<ISeriesRepository, SeriesRepository>();
builder.Services.AddScoped<ISeriesVectorSyncRepository, SeriesVectorSyncRepository>();
builder.Services.AddScoped<ISeriesService, SeriesService>();
builder.Services.AddScoped<IGenreRepository, GenreRepository>();
builder.Services.AddScoped<IGenreService, GenreService>();
builder.Services.AddScoped<ISeriesVectorSyncService, SeriesVectorSyncService>();
builder.Services.AddScoped<SeriesDataSeeder>();

builder.Services.AddSingleton<VectorSyncRetryWorker>();
builder.Services.AddSingleton<IVectorSyncSignal>(sp => sp.GetRequiredService<VectorSyncRetryWorker>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<VectorSyncRetryWorker>());

// Gọi trực tiếp Chapters/Community qua HTTP để lấy số liệu cho Author Studio
builder.Services.AddHttpClient<IChapterStatsClient, ChapterStatsClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Chapters:BaseUrl"] ?? "http://localhost:5103/");
    client.Timeout = TimeSpan.FromSeconds(3);
});
builder.Services.AddHttpClient<IChapterContentClient, ChapterContentClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Chapters:BaseUrl"] ?? "http://localhost:5103/");
    client.Timeout = TimeSpan.FromSeconds(8);
});
builder.Services.AddHttpClient<ISeriesRatingClient, SeriesRatingClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Community:BaseUrl"] ?? "http://localhost:5105/");
    client.Timeout = TimeSpan.FromSeconds(3);
});
builder.Services.AddHttpClient<IReportCleanupClient, ReportCleanupClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Community:BaseUrl"] ?? "http://localhost:5105/");
    client.Timeout = TimeSpan.FromSeconds(3);
});
builder.Services.AddHttpClient<IMediaServiceClient, MediaServiceClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Media:BaseUrl"] ?? "http://localhost:5108/");
    client.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddHttpClient<ISeriesNotificationClient, SeriesNotificationClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Notifications:BaseUrl"] ?? "http://localhost:5106/");
    client.Timeout = TimeSpan.FromSeconds(3);
});
builder.Services.AddHttpClient<IEmbeddingService, GeminiEmbeddingService>((sp, client) =>
{
    var geminiOptions = sp.GetRequiredService<IOptions<GeminiEmbeddingOptions>>().Value;
    var baseUrl = string.IsNullOrWhiteSpace(geminiOptions.BaseUrl)
        ? "https://generativelanguage.googleapis.com/"
        : geminiOptions.BaseUrl.TrimEnd('/') + "/";
    client.BaseAddress = new Uri(baseUrl);
    client.Timeout = TimeSpan.FromSeconds(15);
});
builder.Services.AddHttpClient<IVectorStoreService, QdrantVectorStoreService>((sp, client) =>
{
    var vectorOptions = sp.GetRequiredService<IOptions<VectorSearchOptions>>().Value;
    var baseUrl = string.IsNullOrWhiteSpace(vectorOptions.BaseUrl)
        ? "http://localhost:6333/"
        : vectorOptions.BaseUrl.TrimEnd('/') + "/";
    client.BaseAddress = new Uri(baseUrl);
    client.Timeout = TimeSpan.FromSeconds(8);
});

// HealthChecks
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);

// Swagger
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "JoyleeBook Series API",
        Version = "v1",
        Description = "API quản lý Series (bộ truyện) trong hệ thống JoyleeBook. " +
            "Để gọi API có xác thực, mở Swagger qua Gateway tại /docs/series/swagger/index.html. " +
            "Bearer token được xác thực tại Gateway; gọi trực tiếp Series với token sẽ trả 401."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Chỉ nhập accessToken, không thêm tiền tố Bearer. Sử dụng Swagger qua Gateway."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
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
