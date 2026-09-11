using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using JoyleeBook.Notification.Api.Data;
using JoyleeBook.Notification.Api.HealthChecks;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddDbContext<NotificationDbContext>(options => options.UseSqlServer(
    builder.Configuration.GetConnectionString("Database") ?? throw new InvalidOperationException("Configure ConnectionStrings:Database using environment variables or user secrets.")));
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);
builder.Services.AddSwaggerGen(options => options.SwaggerDoc("v1", new OpenApiInfo { Title = "JoyleeBook Notification API", Version = "v1" }));
var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger(options => options.PreSerializeFilters.Add((document, _) => document.Servers = [new OpenApiServer { Url = "/" }]));
    app.UseSwaggerUI(options => options.SwaggerEndpoint("./v1/swagger.json", "JoyleeBook Notification API v1"));
}
app.MapControllers();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });
app.Run();
public partial class Program { }

