using Microsoft.Extensions.Diagnostics.HealthChecks;
using JoyleeBook.PaymentService.Api.Data;

namespace JoyleeBook.PaymentService.Api.HealthChecks;

public sealed class DatabaseHealthCheck : IHealthCheck
{
    private readonly PaymentDbContext _database;

    public DatabaseHealthCheck(PaymentDbContext database)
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
