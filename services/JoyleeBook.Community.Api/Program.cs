using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using JoyleeBook.Community.Api.Authentication;
using JoyleeBook.Community.Api.Data;
using JoyleeBook.Community.Api.HealthChecks;
using JoyleeBook.Community.Api.Repositories;
using JoyleeBook.Community.Api.Repositories.Interfaces;
using JoyleeBook.Community.Api.Services;
using JoyleeBook.Community.Api.Services.Interfaces;
using JoyleeBook.Community.Api.Services.Notifications;
using JoyleeBook.Community.Api.Services.Notifications.Interfaces;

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
builder.Services.AddOptions<GatewayTrustOptions>()
    .Bind(builder.Configuration.GetSection(GatewayTrustOptions.SectionName))
    .Validate(options => !string.IsNullOrWhiteSpace(options.Key) && Encoding.UTF8.GetByteCount(options.Key) >= 32,
        "Configure GatewayTrust:Key with at least 32 UTF-8 bytes using local configuration or an environment variable.")
    .ValidateOnStart();
// Gọi trực tiếp Series/Chapters (xác minh đối tượng báo cáo) và Notification (báo kết quả xử lý)
builder.Services.AddHttpClient("report-series", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Series:BaseUrl"] ?? "http://localhost:5107/");
    client.Timeout = TimeSpan.FromSeconds(3);
});
builder.Services.AddHttpClient("report-chapters", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Chapters:BaseUrl"] ?? "http://localhost:5103/");
    client.Timeout = TimeSpan.FromSeconds(3);
});
builder.Services.AddScoped<IReportTargetClient, ReportTargetClient>();
builder.Services.AddScoped<IReportContentClient, ReportContentClient>();
builder.Services.AddHttpClient<IReportNotificationClient, ReportNotificationClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Notifications:BaseUrl"] ?? "http://localhost:5106/");
    client.Timeout = TimeSpan.FromSeconds(3);
});
builder.Services.AddSingleton<ReportNotificationDispatcher>();
builder.Services.AddSingleton<IReportNotificationQueue>(sp => sp.GetRequiredService<ReportNotificationDispatcher>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<ReportNotificationDispatcher>());

builder.Services.AddHttpClient<ICommunityNotificationClient, CommunityNotificationClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Notifications:BaseUrl"] ?? "http://localhost:5106/");
    client.Timeout = TimeSpan.FromSeconds(5);
});
builder.Services.AddSingleton<CommunityNotificationDispatcher>();
builder.Services.AddSingleton<ICommunityNotificationQueue>(sp => sp.GetRequiredService<CommunityNotificationDispatcher>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<CommunityNotificationDispatcher>());

builder.Services.AddScoped<IContentReportRepository, ContentReportRepository>();
builder.Services.AddScoped<IContentReportService, ContentReportService>();

// Xác thực bằng header X-User-* do Gateway gửi xuống (Gateway đã kiểm tra JWT trước đó)
builder.Services.AddAuthentication(GatewayHeaderAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, GatewayHeaderAuthenticationHandler>(
        GatewayHeaderAuthenticationHandler.SchemeName, null);
builder.Services.AddAuthorization();

// EF Core kết nối SQL Server, database CommunityDb
builder.Services.AddDbContext<CommunityDbContext>(options => options.UseSqlServer(connectionString));

// Đăng ký DI: mỗi HTTP request tạo 1 instance Repository/Service mới (Scoped)
builder.Services.AddScoped<IRatingRepository, RatingRepository>();
builder.Services.AddScoped<IRatingService, RatingService>();
builder.Services.AddScoped<ICommentRepository, CommentRepository>();
builder.Services.AddScoped<ICommentReportRepository, CommentReportRepository>();
builder.Services.AddScoped<ICommentService, CommentService>();
builder.Services.AddScoped<ICommentReportService, CommentReportService>();
builder.Services.AddScoped<RatingDataSeeder>();

builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "JoyleeBook Community API",
        Version = "v1",
        Description = "API phân hệ Community (Đánh giá - Rating & Bình luận - Comment)."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Access token được Gateway xác thực. Gọi Swagger qua Gateway."
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { new OpenApiSecurityScheme { Reference = new OpenApiReference
            { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }, Array.Empty<string>() }
    });
});

var app = builder.Build();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    await using (var scope = app.Services.CreateAsyncScope())
    {
        var seeder = scope.ServiceProvider.GetRequiredService<RatingDataSeeder>();
        await seeder.SeedAsync();
    }

    app.UseSwagger(options => options.PreSerializeFilters.Add((document, _) => document.Servers = [new OpenApiServer { Url = "/" }]));
    app.UseSwaggerUI(options => options.SwaggerEndpoint("./v1/swagger.json", "JoyleeBook Community API v1"));
}

// Thứ tự bắt buộc: xác thực (biết user là ai) rồi mới phân quyền ([Authorize])
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });

app.Run();

public partial class Program { }
