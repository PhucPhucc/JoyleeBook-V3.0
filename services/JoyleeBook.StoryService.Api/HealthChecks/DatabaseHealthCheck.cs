using Microsoft.Extensions.Diagnostics.HealthChecks;
using JoyleeBook.StoryService.Api.Data;

namespace JoyleeBook.StoryService.Api.HealthChecks;
public sealed class DatabaseHealthCheck(StoryDbContext database) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            return await database.Database.CanConnectAsync(cancellationToken)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("Database unavailable.");
        }
        catch (Exception) { return HealthCheckResult.Unhealthy("Database unavailable."); }
    }
}

