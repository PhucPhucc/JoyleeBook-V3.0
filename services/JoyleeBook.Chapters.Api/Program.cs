using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using JoyleeBook.Chapters.Api.Data;
using JoyleeBook.Chapters.Api.HealthChecks;
using JoyleeBook.Chapters.Api.Repositories.Interfaces;
using JoyleeBook.Chapters.Api.Repositories;
using JoyleeBook.Chapters.Api.Services.Interfaces;
using JoyleeBook.Chapters.Api.Services;

var builder = WebApplication.CreateBuilder(args);
if (builder.Environment.IsDevelopment()
    && string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("Database")))
{
    builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);
}

builder.Services.AddAutoMapper(cfg => cfg.AddMaps(typeof(Program).Assembly));
builder.Services.AddScoped<IChapterRepository, ChapterRepository>();
builder.Services.AddScoped<IChapterService, ChapterService>();
builder.Services.AddScoped<ChapterDataSeeder>();

var connectionString = builder.Configuration.GetConnectionString("Database");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Configure ConnectionStrings:Database using an environment variable or appsettings.Local.json in Development.");
}

builder.Services.AddControllers();
builder.Services.AddDbContext<ChaptersDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);
builder.Services.AddSwaggerGen(options => options.SwaggerDoc("v1", new OpenApiInfo { Title = "JoyleeBook Chapters API", Version = "v1" }));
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
app.MapControllers();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });
app.Run();
public partial class Program { }
