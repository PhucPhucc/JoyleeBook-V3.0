using JoyleeBook.MediaService.Api.Configurations;
using JoyleeBook.MediaService.Api.Interfaces;
using JoyleeBook.MediaService.Api.Services;

using JoyleeBook.MediaService.Api.Authentication;
using Microsoft.AspNetCore.Authentication;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Load cấu hình local
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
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
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health/live");

app.Run();
