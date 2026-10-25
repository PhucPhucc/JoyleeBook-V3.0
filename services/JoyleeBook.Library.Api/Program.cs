using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using JoyleeBook.Library.Api.Data;
using JoyleeBook.Library.Api.HealthChecks;
using JoyleeBook.Library.Api.Repositories;
using JoyleeBook.Library.Api.Repositories.Interface;
using JoyleeBook.Library.Api.Services;
using JoyleeBook.Library.Api.Services.Interfaces;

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

// 1. Controller & Auth dựa trên Gateway Forwarded Header
builder.Services.AddControllers();
builder.Services.AddAuthentication(GatewayHeaderAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, GatewayHeaderAuthenticationHandler>(
        GatewayHeaderAuthenticationHandler.SchemeName, null);
builder.Services.AddAuthorization();

// 2. DbContext
builder.Services.AddDbContext<LibraryDbContext>(options => options.UseSqlServer(
    connectionString,
    sqlOptions => sqlOptions.EnableRetryOnFailure()));

// 3. DI Repositories & Services
builder.Services.AddScoped<ILibraryRepository, LibraryRepository>();
builder.Services.AddScoped<ILibraryService, LibraryService>();
builder.Services.AddScoped<LibraryDataSeeder>();
builder.Services.AddHttpClient<IChapterCatalogClient, ChapterCatalogClient>(client =>
{
    var chaptersBaseUrl = builder.Configuration["Chapters:BaseUrl"] ?? "http://localhost:5103/";
    client.BaseAddress = new Uri(chaptersBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(5);
});
builder.Services.AddHttpClient<ISeriesCatalogClient, SeriesCatalogClient>(client =>
{
    var seriesBaseUrl = builder.Configuration["Series:BaseUrl"] ?? "http://localhost:5107/";
    client.BaseAddress = new Uri(seriesBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(5);
});

// 4. Health Check
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);

// 5. Swagger
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "JoyleeBook Library API", Version = "v1" });
    options.AddSecurityDefinition("GatewayUserId", new OpenApiSecurityScheme
    {
        Name = GatewayHeaderAuthenticationHandler.HeaderUserId,
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Description = "User Id (GUID) được Gateway chuyển tiếp sau khi xác thực."
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                Type = ReferenceType.SecurityScheme,
                Id = "GatewayUserId"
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
        var seeder = scope.ServiceProvider.GetRequiredService<LibraryDataSeeder>();
        await seeder.SeedAsync();
    }

    app.UseSwagger(options => options.PreSerializeFilters.Add((document, _) => document.Servers = [new OpenApiServer { Url = "/" }]));
    app.UseSwaggerUI(options => options.SwaggerEndpoint("./v1/swagger.json", "JoyleeBook Library API v1"));
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });

app.Run();

public partial class Program { }
