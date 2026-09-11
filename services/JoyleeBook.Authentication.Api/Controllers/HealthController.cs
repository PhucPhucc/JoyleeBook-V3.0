using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Diagnostics.HealthChecks;
namespace JoyleeBook.Authentication.Api.Controllers;
[ApiController]
[Route("api/auth/health")]
public sealed class HealthController(HealthCheckService healthChecks) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(ServiceHealth), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ServiceHealth), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var report = await healthChecks.CheckHealthAsync(check => check.Tags.Contains("ready"), cancellationToken);
        var healthy = report.Status == HealthStatus.Healthy;
        return StatusCode(healthy ? 200 : 503, new ServiceHealth("Authentication", healthy ? "Healthy" : "Unhealthy"));
    }
}
public sealed record ServiceHealth(string Service, string Status);

