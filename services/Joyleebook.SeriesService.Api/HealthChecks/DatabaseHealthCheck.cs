using Microsoft.Extensions.Diagnostics.HealthChecks;
using JoyleeBook.SeriesService.Api.Data;

namespace JoyleeBook.SeriesService.Api.HealthChecks;

public sealed class DatabaseHealthCheck : IHealthCheck
{
    private readonly SeriesDbContext _database;

    public DatabaseHealthCheck(SeriesDbContext database)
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
        catch (Exception)
        {
            return HealthCheckResult.Unhealthy("Database unavailable.");
        }
    }
}
