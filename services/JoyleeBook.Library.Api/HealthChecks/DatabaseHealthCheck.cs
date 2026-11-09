using Microsoft.Extensions.Diagnostics.HealthChecks;
using JoyleeBook.Library.Api.Data;
namespace JoyleeBook.Library.Api.HealthChecks;
public sealed class DatabaseHealthCheck : IHealthCheck
{
    private readonly LibraryDbContext _database;

    public DatabaseHealthCheck(LibraryDbContext database)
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

