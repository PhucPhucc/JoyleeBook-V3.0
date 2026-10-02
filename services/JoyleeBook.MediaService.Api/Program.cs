using JoyleeBook.MediaService.Api.Configurations;
using JoyleeBook.MediaService.Api.Interfaces;
using JoyleeBook.MediaService.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Load cấu hình local
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Đăng ký Cloudinary Service
builder.Services.Configure<CloudinaryOptions>(builder.Configuration.GetSection(CloudinaryOptions.SectionName));
builder.Services.AddScoped<ICloudinaryService, CloudinaryService>();

// Health Checks
builder.Services.AddHealthChecks();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();
app.MapHealthChecks("/health/live");

app.Run();
