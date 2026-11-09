using JoyleeBook.MediaService.Api.Configurations;
using JoyleeBook.MediaService.Api.Interfaces;
using JoyleeBook.MediaService.Api.Services;
using JoyleeBook.MediaService.Api.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.OpenApi.Models;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Load cấu hình local
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "JoyleeBook Media API",
        Version = "v1",
        Description = "API tải lên và quản lý ảnh (Avatar, Bìa truyện) trong hệ thống JoyleeBook. " +
            "Để gọi API có xác thực, mở Swagger qua Gateway tại /docs/media/swagger/index.html. " +
            "Bearer token được xác thực tại Gateway; gọi trực tiếp Media với token sẽ trả 401."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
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

builder.Services.AddOptions<GatewayTrustOptions>()
    .Bind(builder.Configuration.GetSection(GatewayTrustOptions.SectionName))
    .Validate(options => !string.IsNullOrWhiteSpace(options.Key) && Encoding.UTF8.GetByteCount(options.Key) >= 32,
        "Configure GatewayTrust:Key with at least 32 UTF-8 bytes using local configuration or an environment variable.")
    .ValidateOnStart();
builder.Services.AddAuthentication(GatewayHeaderAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, GatewayHeaderAuthenticationHandler>(
        GatewayHeaderAuthenticationHandler.SchemeName, null);
builder.Services.AddAuthorization();

// Đăng ký Cloudinary Service
builder.Services.Configure<CloudinaryOptions>(builder.Configuration.GetSection(CloudinaryOptions.SectionName));
builder.Services.AddScoped<ICloudinaryService, CloudinaryService>();

// Health Checks
builder.Services.AddHealthChecks();

var app = builder.Build();

var cloudinaryOptions = app.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<CloudinaryOptions>>().Value;
if (!cloudinaryOptions.IsConfigured)
{
    app.Logger.LogWarning(
        "Cloudinary chưa được cấu hình (Cloudinary:CloudName, Cloudinary:ApiKey, Cloudinary:ApiSecret). Upload ảnh sẽ trả về 503.");
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger(options =>
        options.PreSerializeFilters.Add((document, _) =>
            document.Servers = [new OpenApiServer { Url = "/" }]));

    app.UseSwaggerUI(options =>
        options.SwaggerEndpoint("./v1/swagger.json", "JoyleeBook Media API v1"));
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health/live");

app.Run();
