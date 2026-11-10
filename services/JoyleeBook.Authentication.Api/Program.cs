using AutoMapper;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.OData;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using JoyleeBook.Authentication.Api.Data;
using JoyleeBook.Authentication.Api.Data.Seeders;
using JoyleeBook.Authentication.Api.Entities;
using JoyleeBook.Authentication.Api.HealthChecks;
using JoyleeBook.Authentication.Api.Hubs;
using JoyleeBook.Authentication.Api.OData;
using JoyleeBook.Authentication.Api.Options;
using JoyleeBook.Authentication.Api.Repositories;
using JoyleeBook.Authentication.Api.Repositories.Interfaces;
using JoyleeBook.Authentication.Api.Services;
using JoyleeBook.Authentication.Api.Services.Interfaces;
using JoyleeBook.Authentication.Api.Services.Notifications;
using JoyleeBook.Authentication.Api.Services.Notifications.Interfaces;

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

builder.Services.AddControllers()
    .AddOData(options => options
        .Select()
        .Filter()
        .OrderBy()
        .Count()
        .SetMaxTop(UserEdmModel.MaxPageSize)
        .AddRouteComponents(UserEdmModel.RoutePrefix, UserEdmModel.Build()));
builder.Services.AddSignalR();
builder.Services.AddDbContext<AuthenticationDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddScoped<AdminAccountSeeder>();
builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .ValidateDataAnnotations()
    .Validate(options => Encoding.UTF8.GetByteCount(options.Key) >= 32, "Jwt:Key must contain at least 32 UTF-8 bytes.")
    .ValidateOnStart();
var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
if (Encoding.UTF8.GetByteCount(jwtOptions.Key) < 32)
{
    throw new InvalidOperationException("Configure Jwt:Key with at least 32 UTF-8 bytes using an environment variable or appsettings.Local.json in Development.");
}
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var jwtId = context.Principal?.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
                if (string.IsNullOrWhiteSpace(jwtId))
                {
                    context.Fail("The access token does not contain a jti claim.");
                    return;
                }

                var revocations = context.HttpContext.RequestServices.GetRequiredService<ITokenRevocationService>();
                if (await revocations.IsRevokedAsync(jwtId, context.HttpContext.RequestAborted))
                {
                    context.Fail("The access token has been revoked.");
                }
            }
        };
    });
builder.Services.AddAutoMapper(cfg => cfg.AddMaps(typeof(Program).Assembly));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IPasswordHasher<UserAccount>, PasswordHasher<UserAccount>>();
builder.Services.AddScoped<IUserAccountRepository, UserAccountRepository>();
builder.Services.AddScoped<IRevokedAccessTokenRepository, RevokedAccessTokenRepository>();
builder.Services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IRefreshTokenService, RefreshTokenService>();
builder.Services.Configure<GoogleAuthenticationOptions>(
    builder.Configuration.GetSection(GoogleAuthenticationOptions.SectionName));
builder.Services.AddScoped<IGoogleIdTokenValidator, GoogleIdTokenValidator>();
builder.Services.Configure<SmtpOptions>(
    builder.Configuration.GetSection(SmtpOptions.SectionName));
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IAuthenticationService, AuthenticationService>();
builder.Services.AddScoped<ITokenRevocationService, TokenRevocationService>();
builder.Services.AddScoped<IAccessTokenValidationService, AccessTokenValidationService>();
builder.Services.AddScoped<IUserManagementService, UserManagementService>();
builder.Services.AddSingleton<IAccountSessionNotifier, AccountSessionNotifier>();
builder.Services.AddMemoryCache();
builder.Services.AddScoped<IEmailVerificationService, EmailVerificationService>();
builder.Services.AddScoped<IProfileService, ProfileService>();

builder.Services.AddOptions<GatewayTrustOptions>()
    .Bind(builder.Configuration.GetSection(GatewayTrustOptions.SectionName));

builder.Services.AddHttpClient<IAuthNotificationClient, AuthNotificationClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Notifications:BaseUrl"] ?? "http://localhost:5106/");
    client.Timeout = TimeSpan.FromSeconds(5);
});
builder.Services.AddSingleton<AuthNotificationDispatcher>();
builder.Services.AddSingleton<IAuthNotificationQueue>(sp => sp.GetRequiredService<AuthNotificationDispatcher>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<AuthNotificationDispatcher>());

builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "JoyleeBook Authentication API", Version = "v1" });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Access token được Gateway xác thực. Gọi Swagger qua Gateway."
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { new OpenApiSecurityScheme { Reference = new OpenApiReference
            { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }, Array.Empty<string>() }
    });
});
var app = builder.Build();
app.Services.GetRequiredService<IMapper>().ConfigurationProvider.AssertConfigurationIsValid();
await using (var scope = app.Services.CreateAsyncScope())
{
    var adminSeeder = scope.ServiceProvider.GetRequiredService<AdminAccountSeeder>();
    await adminSeeder.SeedAsync();
    if (app.Environment.IsDevelopment())
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<AuthenticationDbContext>();
        await DemoDataSeeder.SeedAsync(dbContext);
    }
}
if (app.Environment.IsDevelopment())
{
    app.UseSwagger(options => options.PreSerializeFilters.Add((document, _) => document.Servers = [new OpenApiServer { Url = "/" }]));
    app.UseSwaggerUI(options => options.SwaggerEndpoint("./v1/swagger.json", "JoyleeBook Authentication API v1"));
}
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<AccountHub>(AccountHub.Path);
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });
app.Run();
public partial class Program { }
