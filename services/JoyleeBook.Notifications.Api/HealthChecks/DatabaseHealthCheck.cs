using Microsoft.Extensions.Diagnostics.HealthChecks;
using JoyleeBook.Notifications.Api.Data;

namespace JoyleeBook.Notifications.Api.HealthChecks;
public sealed class DatabaseHealthCheck : IHealthCheck
{
    private readonly NotificationDbContext _database;

    public DatabaseHealthCheck(NotificationDbContext database)
    {
        _database = database;
    }
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _database.Database.CanConnectAsync(cancellationToken)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("Database unavailable.");
        }
        catch (Exception) { return HealthCheckResult.Unhealthy("Database unavailable."); }
    }
}

