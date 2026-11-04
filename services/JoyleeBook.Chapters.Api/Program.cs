using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Authentication;
using JoyleeBook.Chapters.Api.Authentication;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using JoyleeBook.Chapters.Api.Data;
using JoyleeBook.Chapters.Api.HealthChecks;
using JoyleeBook.Chapters.Api.Repositories.Interfaces;
using JoyleeBook.Chapters.Api.Repositories;
using JoyleeBook.Chapters.Api.Services.Interfaces;
using JoyleeBook.Chapters.Api.Services;

using JoyleeBook.Chapters.Api.Options;
using JoyleeBook.Chapters.Api.Services.Community;
using JoyleeBook.Chapters.Api.Services.Community.Interfaces;
using JoyleeBook.Chapters.Api.Services.Library;
using JoyleeBook.Chapters.Api.Services.Notifications;
using JoyleeBook.Chapters.Api.Services.Notifications.Interfaces;
using JoyleeBook.Chapters.Api.Services.VectorSync;
using JoyleeBook.Chapters.Api.Services.VectorSync.Interfaces;

var builder = WebApplication.CreateBuilder(args);
if (builder.Environment.IsDevelopment()
    && string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("Database")))
{
    builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);
}

builder.Services.AddAutoMapper(cfg => cfg.AddMaps(typeof(Program).Assembly));
builder.Services.AddSingleton<IChapterHtmlSanitizer, ChapterHtmlSanitizer>();
builder.Services.AddScoped<IChapterRepository, ChapterRepository>();
builder.Services.AddScoped<IChapterService, ChapterService>();
builder.Services.AddScoped<ChapterDataSeeder>();

builder.Services.AddOptions<GatewayTrustOptions>()
    .Bind(builder.Configuration.GetSection(GatewayTrustOptions.SectionName));

builder.Services.AddHttpClient<IChapterNotificationClient, ChapterNotificationClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Notifications:BaseUrl"] ?? "http://localhost:5106/");
    client.Timeout = TimeSpan.FromSeconds(5);
});
builder.Services.AddSingleton<ChapterNotificationDispatcher>();
builder.Services.AddSingleton<IChapterNotificationQueue>(sp => sp.GetRequiredService<ChapterNotificationDispatcher>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<ChapterNotificationDispatcher>());

builder.Services.AddHttpClient<ISeriesVectorSyncClient, SeriesVectorSyncClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Series:BaseUrl"] ?? "http://localhost:5107/");
    client.Timeout = TimeSpan.FromSeconds(5);
});
builder.Services.AddSingleton<SeriesVectorSyncDispatcher>();
builder.Services.AddSingleton<ISeriesVectorSyncQueue>(sp => sp.GetRequiredService<SeriesVectorSyncDispatcher>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<SeriesVectorSyncDispatcher>());

builder.Services.AddHttpClient<ILibraryCatalogClient, LibraryCatalogClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Library:BaseUrl"] ?? "http://localhost:5104/");
    client.Timeout = TimeSpan.FromSeconds(5);
});

builder.Services.AddHttpClient<IReportCleanupClient, ReportCleanupClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Community:BaseUrl"] ?? "http://localhost:5105/");
    client.Timeout = TimeSpan.FromSeconds(3);
});

var connectionString = builder.Configuration.GetConnectionString("Database");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Configure ConnectionStrings:Database using an environment variable or appsettings.Local.json in Development.");
}

builder.Services
    .AddAuthentication(GatewayHeaderAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, GatewayHeaderAuthenticationHandler>(
        GatewayHeaderAuthenticationHandler.SchemeName, null);

builder.Services.AddAuthorization();

builder.Services.AddControllers();
builder.Services.AddDbContext<ChaptersDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "JoyleeBook Chapters API",
        Version = "v1",
        Description = "Để gọi API có xác thực, mở Swagger qua Gateway tại /docs/chapters/swagger/index.html. " +
            "Bearer token được xác thực tại Gateway; gọi trực tiếp Chapters với token sẽ trả 401."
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
app.Services.GetRequiredService<IMapper>().ConfigurationProvider.AssertConfigurationIsValid();

if (app.Environment.IsDevelopment())
{
    await using (var scope = app.Services.CreateAsyncScope())
    {
        var seeder = scope.ServiceProvider.GetRequiredService<ChapterDataSeeder>();
        await seeder.SeedAsync();
    }

    app.UseSwagger(options => options.PreSerializeFilters.Add((document, _) => document.Servers = [new OpenApiServer { Url = "/" }]));
    app.UseSwaggerUI(options => options.SwaggerEndpoint("./v1/swagger.json", "JoyleeBook Chapters API v1"));
}
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });
app.Run();
public partial class Program { }
