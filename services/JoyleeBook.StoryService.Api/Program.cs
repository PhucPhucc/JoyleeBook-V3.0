using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using JoyleeBook.StoryService.Api.Data;
using JoyleeBook.StoryService.Api.HealthChecks;
using JoyleeBook.StoryService.Api.Mapper;
using JoyleeBook.StoryService.Api.Repository;
using JoyleeBook.StoryService.Api.Services;
using JoyleeBook.StoryService.Api.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);
if (builder.Environment.IsDevelopment()
    && string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("Database")))
{
    builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);
}

var connectionString = builder.Configuration.GetConnectionString("Database");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Configure ConnectionStrings:Database using an environment variable or appsettings.Local.json in Development.");
}

builder.Services.AddControllers();
builder.Services.AddDbContext<StoryDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddScoped<IStoryRepository, StoryRepository>();
builder.Services.AddScoped<IStoryService, StoryService>();
builder.Services.AddAutoMapper(
    cfg => { },
    typeof(StoryProfile)
);
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);
builder.Services.AddSwaggerGen(options => options.SwaggerDoc("v1", new OpenApiInfo { Title = "JoyleeBook Story API", Version = "v1" }));
var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger(options => options.PreSerializeFilters.Add((document, _) => document.Servers = [new OpenApiServer { Url = "/" }]));
    app.UseSwaggerUI(options => options.SwaggerEndpoint("./v1/swagger.json", "JoyleeBook Story API v1"));
}
app.MapControllers();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });
app.Run();
public partial class Program { }
