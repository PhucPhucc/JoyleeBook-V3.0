using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using JoyleeBook.Authentication.Api.Data;
using JoyleeBook.Authentication.Api.Entities;
using JoyleeBook.Authentication.Api.HealthChecks;
using JoyleeBook.Authentication.Api.Options;
using JoyleeBook.Authentication.Api.Repositories;
using JoyleeBook.Authentication.Api.Repositories.Interfaces;
using JoyleeBook.Authentication.Api.Services;
using JoyleeBook.Authentication.Api.Services.Interfaces;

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

// Explicit deployment job mode: never seed demo data during normal API startup.
if (args.Contains("--seed-demo", StringComparer.Ordinal))
{
    if (!builder.Environment.IsDevelopment())
        throw new InvalidOperationException("Demo seed jobs may only run in Development.");
    await using var database = new AuthenticationDbContext(
        new DbContextOptionsBuilder<AuthenticationDbContext>().UseSqlServer(connectionString).Options);
    await DemoDataSeeder.SeedAsync(database, builder.Configuration);
    if (!string.IsNullOrWhiteSpace(builder.Configuration["AdminSeed:Password"]))
        await new AdminAccountSeeder(database, new PasswordHasher<UserAccount>(), builder.Configuration).SeedAsync();
    Console.WriteLine("Authentication seed job completed.");
    return;
}

builder.Services.AddControllers();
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
                var userAccountIdValue = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? context.Principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
                var role = context.Principal?.FindFirst(ClaimTypes.Role)?.Value;
                if (string.IsNullOrWhiteSpace(jwtId)
                    || !Guid.TryParse(userAccountIdValue, out var userAccountId)
                    || string.IsNullOrWhiteSpace(role))
                {
                    context.Fail("The access token does not contain the required claims.");
                    return;
                }

                var tokenValidation = context.HttpContext.RequestServices
                    .GetRequiredService<IAccessTokenValidationService>();
                if (!await tokenValidation.IsValidAsync(
                        jwtId,
                        userAccountId,
                        role,
                        context.HttpContext.RequestAborted))
                {
                    context.Fail("The access token is no longer valid for this account.");
                }
            }
        };
    });
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IPasswordHasher<UserAccount>, PasswordHasher<UserAccount>>();
builder.Services.AddScoped<IUserAccountRepository, UserAccountRepository>();
builder.Services.AddScoped<IRevokedAccessTokenRepository, RevokedAccessTokenRepository>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IAuthenticationService, AuthenticationService>();
builder.Services.AddScoped<ITokenRevocationService, TokenRevocationService>();
builder.Services.AddScoped<IAccessTokenValidationService, AccessTokenValidationService>();
builder.Services.AddScoped<IUserManagementService, UserManagementService>();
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
        In = ParameterLocation.Header
    });
});
var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
{
    var adminSeeder = scope.ServiceProvider.GetRequiredService<AdminAccountSeeder>();
    await adminSeeder.SeedAsync();
}
if (app.Environment.IsDevelopment())
{
    app.UseSwagger(options => options.PreSerializeFilters.Add((document, _) => document.Servers = [new OpenApiServer { Url = "/" }]));
    app.UseSwaggerUI(options => options.SwaggerEndpoint("./v1/swagger.json", "JoyleeBook Authentication API v1"));
}
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });
app.Run();
public partial class Program { }
