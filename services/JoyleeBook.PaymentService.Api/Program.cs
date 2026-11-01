using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using JoyleeBook.PaymentService.Api.Authentication;
using JoyleeBook.PaymentService.Api.Data;
using JoyleeBook.PaymentService.Api.HealthChecks;
using JoyleeBook.PaymentService.Api.Services;
using JoyleeBook.PaymentService.Api.Services.Interfaces;
using JoyleeBook.PaymentService.Api.Services.Options;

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

builder.Services.Configure<PaymentOptions>(builder.Configuration.GetSection(PaymentOptions.SectionName));
builder.Services.Configure<PayOsOptions>(builder.Configuration.GetSection(PayOsOptions.SectionName));

builder.Services.AddAuthentication(GatewayHeaderAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, GatewayHeaderAuthenticationHandler>(
        GatewayHeaderAuthenticationHandler.SchemeName, null);

builder.Services.AddAuthorization();

builder.Services.AddDbContext<PaymentDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddHttpClient<IPayOsService, PayOsService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(8);
});

builder.Services.AddHttpClient<ISeriesServiceClient, SeriesServiceClient>(client =>
{
    var seriesBaseUrl = builder.Configuration["Series:BaseUrl"] ?? "http://series:8080/";
    client.BaseAddress = new Uri(seriesBaseUrl.EndsWith('/') ? seriesBaseUrl : seriesBaseUrl + "/");
    client.Timeout = TimeSpan.FromSeconds(5);
});

builder.Services.AddScoped<IPaymentService, PaymentService>();

builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);

builder.Services.AddSwaggerGen(options =>
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "JoyleeBook Payment API", Version = "v1" }));

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger(options => options.PreSerializeFilters.Add((document, _) => document.Servers = [new OpenApiServer { Url = "/" }]));
    app.UseSwaggerUI(options => options.SwaggerEndpoint("./v1/swagger.json", "JoyleeBook Payment API v1"));
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });

app.Run();

public partial class Program { }
