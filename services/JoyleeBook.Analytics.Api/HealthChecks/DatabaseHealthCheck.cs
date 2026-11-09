using Microsoft.Extensions.Diagnostics.HealthChecks;
using JoyleeBook.Analytics.Api.Data;

namespace JoyleeBook.Analytics.Api.HealthChecks;
public sealed class DatabaseHealthCheck : IHealthCheck
{
    private readonly AnalyticsDbContext _database;

    public DatabaseHealthCheck(AnalyticsDbContext database)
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

