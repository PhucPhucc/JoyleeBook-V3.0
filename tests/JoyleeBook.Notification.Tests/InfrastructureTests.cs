using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace JoyleeBook.Notification.Tests;
public sealed class InfrastructureTests
{
    private static WebApplicationFactory<Program> Create(string environment) => new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        builder.UseEnvironment(environment).UseSetting("ConnectionStrings:Database", "Server=127.0.0.1,1;Database=NotificationDb;User Id=test;Password=Unavailable123!;Connect Timeout=1;Encrypt=False"));

    [Fact]
    public async Task Database_failure_keeps_liveness_and_hides_details()
    {
        using var app = Create("Development");
        using var client = app.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live")).StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync("/health/ready")).StatusCode);
        var response = await client.GetAsync("/api/notifications/health");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("{\"service\":\"Notification\",\"status\":\"Unhealthy\"}", await response.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/notifications")).StatusCode);
    }

    [Fact]
    public async Task Development_document_only_exposes_routed_health_endpoint()
    {
        using var app = Create("Development");
        using var client = app.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/swagger/index.html")).StatusCode);
        using var document = JsonDocument.Parse(await client.GetStringAsync("/swagger/v1/swagger.json"));
        Assert.Equal("/", document.RootElement.GetProperty("servers")[0].GetProperty("url").GetString());
        var path = Assert.Single(document.RootElement.GetProperty("paths").EnumerateObject());
        Assert.Equal("/api/notifications/health", path.Name);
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
}

