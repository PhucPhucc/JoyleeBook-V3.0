using Microsoft.Extensions.Diagnostics.HealthChecks;
using JoyleeBook.Notifications.Api.Data;

namespace JoyleeBook.Notifications.Api.HealthChecks;
public sealed class DatabaseHealthCheck(NotificationDbContext database) : IHealthCheck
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

