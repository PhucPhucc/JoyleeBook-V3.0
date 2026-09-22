using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using JoyleeBook.Authentication.Api.Data;
using JoyleeBook.Authentication.Api.Controllers;
using JoyleeBook.Authentication.Api.DTOs;
using JoyleeBook.Authentication.Api.Entities;
using JoyleeBook.Authentication.Api.Repositories.Interfaces;
using JoyleeBook.Authentication.Api.Services;
using Xunit;

namespace JoyleeBook.Authentication.Tests;
public sealed class InfrastructureTests
{
    private const string JwtKey = "integration-test-signing-key-at-least-32-bytes";

    private static WebApplicationFactory<Program> Create(string environment) => new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        builder.UseEnvironment(environment)
            .UseSetting("ConnectionStrings:Database", "Server=127.0.0.1,1;Database=AuthenticationDb;User Id=test;Password=Unavailable123!;Connect Timeout=1;Encrypt=False")
            .UseSetting("Jwt:Key", JwtKey));

    private static WebApplicationFactory<Program> CreateForSignIn()
    {
        var databaseName = $"authentication-tests-{Guid.NewGuid()}";
        return Create("Development").WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AuthenticationDbContext>>();
                services.RemoveAll<AuthenticationDbContext>();
                services.AddDbContext<AuthenticationDbContext>(options =>
                    options.UseInMemoryDatabase(databaseName));
            }));
    }

    private static async Task<UserAccount> AddAccountAsync(
        WebApplicationFactory<Program> app,
        string username = "reader",
        string password = "CorrectPassword123!",
        bool isActive = true)
    {
        using var scope = app.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<AuthenticationDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<UserAccount>>();
        var account = new UserAccount
        {
            Id = Guid.NewGuid(),
            Username = username,
            NormalizedUsername = username.ToUpperInvariant(),
            Role = "Reader",
            IsActive = isActive
        };
        account.PasswordHash = hasher.HashPassword(account, password);
        database.UserAccounts.Add(account);
        await database.SaveChangesAsync();
        return account;
    }

    private static async Task<SignInResponse> SignInAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/auth/sign-in",
            new { username = "reader", password = "CorrectPassword123!" });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<SignInResponse>())!;
    }

    private static async Task<HttpResponseMessage> SignOutAsync(HttpClient client, string accessToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/sign-out");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return await client.SendAsync(request);
    }

    [Fact]
    public async Task Database_failure_keeps_liveness_and_hides_details()
    {
        using var app = Create("Development");
        using var client = app.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live")).StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync("/health/ready")).StatusCode);
        var response = await client.GetAsync("/api/auth/health");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("{\"service\":\"Authentication\",\"status\":\"Unhealthy\"}", await response.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/auth")).StatusCode);
    }

    [Fact]
    public async Task Development_document_exposes_health_and_authentication_endpoints()
    {
        using var app = Create("Development");
        using var client = app.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/swagger/index.html")).StatusCode);
        using var document = JsonDocument.Parse(await client.GetStringAsync("/swagger/v1/swagger.json"));
        Assert.Equal("/", document.RootElement.GetProperty("servers")[0].GetProperty("url").GetString());
        var paths = document.RootElement.GetProperty("paths");
        Assert.True(paths.TryGetProperty("/api/auth/health", out _));
        Assert.True(paths.TryGetProperty("/api/auth/sign-in", out _));
        Assert.True(paths.TryGetProperty("/api/auth/sign-out", out _));
    }

    [Theory]
    [InlineData("/swagger/index.html")]
    [InlineData("/swagger/v1/swagger.json")]
    public async Task Production_disables_swagger(string path)
    {
        using var app = Create("Production");
        using var client = app.CreateClient();
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(path)).StatusCode);
    }

    [Fact]
    public async Task Sign_in_returns_access_token_with_expected_claims()
    {
        using var app = CreateForSignIn();
        var account = await AddAccountAsync(app);
        using var client = app.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/sign-in", new { username = " READER ", password = "CorrectPassword123!" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<SignInResponse>();
        Assert.NotNull(result);
        Assert.Equal("Bearer", result.TokenType);
        Assert.True(result.ExpiresAtUtc > DateTimeOffset.UtcNow);
        var token = new JwtSecurityTokenHandler().ReadJwtToken(result.AccessToken);
        Assert.Equal("JoyleeBook.Authentication", token.Issuer);
        Assert.Contains("JoyleeBook.Api", token.Audiences);
        Assert.Equal(account.Id.ToString(), token.Subject);
        Assert.Equal("reader", token.Claims.Single(claim => claim.Type == JwtRegisteredClaimNames.UniqueName).Value);
        Assert.Equal("Reader", token.Claims.Single(claim => claim.Type == ClaimTypes.Role).Value);
        new JwtSecurityTokenHandler().ValidateToken(result.AccessToken, new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = "JoyleeBook.Authentication",
            ValidateAudience = true,
            ValidAudience = "JoyleeBook.Api",
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        }, out _);
    }

    [Theory]
    [InlineData("reader", "WrongPassword123!", true)]
    [InlineData("missing", "CorrectPassword123!", true)]
    [InlineData("reader", "CorrectPassword123!", false)]
    public async Task Sign_in_rejects_invalid_credentials_without_revealing_the_reason(
        string username,
        string password,
        bool isActive)
    {
        using var app = CreateForSignIn();
        await AddAccountAsync(app, isActive: isActive);
        using var client = app.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/sign-in", new { username, password });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("{\"message\":\"Invalid username or password.\"}", await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("", "Password123!")]
    [InlineData("   ", "Password123!")]
    [InlineData("reader", "")]
    [InlineData("reader", "   ")]
    public async Task Sign_in_rejects_invalid_request(string username, string password)
    {
        using var app = CreateForSignIn();
        using var client = app.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/sign-in", new { username, password });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public void Missing_jwt_key_prevents_application_startup()
    {
        using var app = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseEnvironment("Production")
                .UseSetting("ConnectionStrings:Database", "Server=127.0.0.1,1;Database=AuthenticationDb;User Id=test;Password=Unavailable123!;Connect Timeout=1;Encrypt=False"));

        var exception = Assert.Throws<InvalidOperationException>(() => app.CreateClient());

        Assert.Contains("Configure Jwt:Key", exception.ToString());
    }

    [Fact]
    public async Task Sign_out_revokes_only_the_current_access_token()
    {
        using var app = CreateForSignIn();
        var account = await AddAccountAsync(app);
        using var client = app.CreateClient();
        var firstSession = await SignInAsync(client);
        var secondSession = await SignInAsync(client);
        var firstJwtId = new JwtSecurityTokenHandler().ReadJwtToken(firstSession.AccessToken).Id;
        var secondJwtId = new JwtSecurityTokenHandler().ReadJwtToken(secondSession.AccessToken).Id;

        var firstSignOut = await SignOutAsync(client, firstSession.AccessToken);

        Assert.Equal(HttpStatusCode.NoContent, firstSignOut.StatusCode);
        using (var scope = app.Services.CreateScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<AuthenticationDbContext>();
            var revoked = Assert.Single(await database.RevokedAccessTokens.AsNoTracking().ToListAsync());
            Assert.Equal(firstJwtId, revoked.JwtId);
            Assert.Equal(account.Id, revoked.UserAccountId);
            Assert.True(revoked.RevokedAtUtc <= DateTimeOffset.UtcNow);
            Assert.Equal(firstSession.ExpiresAtUtc.ToUnixTimeSeconds(), revoked.ExpiresAtUtc.ToUnixTimeSeconds());
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await SignOutAsync(client, firstSession.AccessToken)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await SignOutAsync(client, secondSession.AccessToken)).StatusCode);

        using var verificationScope = app.Services.CreateScope();
        var verificationDatabase = verificationScope.ServiceProvider.GetRequiredService<AuthenticationDbContext>();
        var revokedJwtIds = await verificationDatabase.RevokedAccessTokens
            .AsNoTracking()
            .Select(token => token.JwtId)
            .ToListAsync();
        Assert.Contains(firstJwtId, revokedJwtIds);
        Assert.Contains(secondJwtId, revokedJwtIds);
    }

    [Fact]
    public async Task Sign_out_rejects_missing_or_invalid_token_without_storing_revocation()
    {
        using var app = CreateForSignIn();
        await AddAccountAsync(app);
        using var client = app.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/auth/sign-out", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SignOutAsync(client, "not-a-jwt")).StatusCode);

        using var scope = app.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<AuthenticationDbContext>();
        Assert.Empty(await database.RevokedAccessTokens.AsNoTracking().ToListAsync());
    }

    [Fact]
    public void Business_flow_preserves_controller_service_repository_boundaries()
    {
        var controllerDependencies = typeof(AuthenticationController).GetConstructors().Single()
            .GetParameters()
            .Select(parameter => parameter.ParameterType)
            .ToArray();
        Assert.DoesNotContain(controllerDependencies, type => type == typeof(AuthenticationDbContext));
        Assert.DoesNotContain(controllerDependencies, type => type.Namespace?.Contains("Repositories") == true);

        var authenticationDependencies = typeof(AuthenticationService).GetConstructors().Single()
            .GetParameters()
            .Select(parameter => parameter.ParameterType)
            .ToArray();
        Assert.Contains(typeof(IUserAccountRepository), authenticationDependencies);
        Assert.DoesNotContain(typeof(AuthenticationDbContext), authenticationDependencies);

        var revocationDependencies = typeof(TokenRevocationService).GetConstructors().Single()
            .GetParameters()
            .Select(parameter => parameter.ParameterType)
            .ToArray();
        Assert.Contains(typeof(IRevokedAccessTokenRepository), revocationDependencies);
        Assert.DoesNotContain(typeof(AuthenticationDbContext), revocationDependencies);
    }
}

