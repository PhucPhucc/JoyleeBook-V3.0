using Microsoft.Extensions.Diagnostics.HealthChecks;
using JoyleeBook.Authentication.Api.Data;
namespace JoyleeBook.Authentication.Api.HealthChecks;
public sealed class DatabaseHealthCheck : IHealthCheck
{
    private readonly AuthenticationDbContext _database;

    public DatabaseHealthCheck(AuthenticationDbContext database)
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

