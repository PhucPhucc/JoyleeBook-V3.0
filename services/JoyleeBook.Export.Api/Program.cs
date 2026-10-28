using System.Text;
using JoyleeBook.Export.Api.Authentication;
using JoyleeBook.Export.Api.Configurations;
using JoyleeBook.Export.Api.Services;
using JoyleeBook.Export.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.OpenApi.Models;
using QuestPDF.Drawing;
using QuestPDF.Infrastructure;

// QuestPDF Community license (miễn phí cho tổ chức doanh thu dưới 1 triệu USD/năm); phải đặt trước lần sinh PDF đầu tiên.
QuestPDF.Settings.License = LicenseType.Community;
// Ký tự ngoài font nhúng (emoji...) hiển thị thành ô trống thay vì làm hỏng cả file.
QuestPDF.Settings.ThrowOnMissingTextGlyphs = false;
RegisterEmbeddedFonts();

var builder = WebApplication.CreateBuilder(args);

// Cấu hình local (ignored) cho GatewayTrust:Key và BaseUrl khi chạy bằng dotnet.
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "JoyleeBook Export API",
        Version = "v1",
        Description = "Xuất bộ truyện ra PDF/EPUB. Gọi qua Gateway tại /docs/export/swagger/index.html; " +
            "Bearer token được xác thực tại Gateway, gọi trực tiếp Export với token sẽ trả 401."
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
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddOptions<GatewayTrustOptions>()
    .Bind(builder.Configuration.GetSection(GatewayTrustOptions.SectionName))
    .Validate(options => !string.IsNullOrWhiteSpace(options.Key) && Encoding.UTF8.GetByteCount(options.Key) >= 32,
        "Configure GatewayTrust:Key with at least 32 UTF-8 bytes using local configuration or an environment variable.")
    .ValidateOnStart();
builder.Services.AddOptions<ExportOptions>()
    .Bind(builder.Configuration.GetSection(ExportOptions.SectionName))
    .Validate(options => options.MaxChapters > 0 && options.CoverMaxBytes > 0 && options.CoverTimeoutSeconds > 0,
        "Export:MaxChapters, Export:CoverMaxBytes và Export:CoverTimeoutSeconds phải lớn hơn 0.")
    .ValidateOnStart();

builder.Services.AddAuthentication(GatewayHeaderAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, GatewayHeaderAuthenticationHandler>(
        GatewayHeaderAuthenticationHandler.SchemeName, null);
builder.Services.AddAuthorization();

builder.Services.AddHttpClient<ISeriesCatalogClient, SeriesCatalogClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Series:BaseUrl"] ?? "http://localhost:5107/");
    client.Timeout = TimeSpan.FromSeconds(5);
});
builder.Services.AddHttpClient<IChapterContentClient, ChapterContentClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Chapters:BaseUrl"] ?? "http://localhost:5103/");
    client.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddHttpClient<ICoverImageFetcher, CoverImageFetcher>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(10);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("JoyleeBook-Export/1.0");
});

builder.Services.AddSingleton<IHtmlContentConverter, HtmlContentConverter>();
builder.Services.AddSingleton<IBookBuilder, PdfBookBuilder>();
builder.Services.AddSingleton<IBookBuilder, EpubBookBuilder>();
builder.Services.AddScoped<ISeriesExportService, SeriesExportService>();

builder.Services.AddHealthChecks();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger(options => options.PreSerializeFilters.Add((document, _) => document.Servers = [new OpenApiServer { Url = "/" }]));
    app.UseSwaggerUI(options => options.SwaggerEndpoint("./v1/swagger.json", "JoyleeBook Export API v1"));
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
// Export không có database: live và ready chỉ xác nhận tiến trình đang chạy.
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = _ => false });

app.Run();

static void RegisterEmbeddedFonts()
{
    var assembly = typeof(Program).Assembly;
    foreach (var resourceName in assembly.GetManifestResourceNames().Where(name => name.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase)))
    {
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Không đọc được font nhúng {resourceName}.");
        FontManager.RegisterFontFromStream(stream);
    }
}

public partial class Program { }
