using JoyleeBook.Analytics.Api.Messaging;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace JoyleeBook.Analytics.Api.HealthChecks;

/// <summary>Endpoint ghi nhận tương tác cần broker, nên broker là một điều kiện của readiness.</summary>
public sealed class BrokerHealthCheck(RabbitMqConnectionProvider connections) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var connection = await connections.GetConnectionAsync(cancellationToken);
            return connection.IsOpen
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("Message broker unavailable.");
        }
        catch (Exception) { return HealthCheckResult.Unhealthy("Message broker unavailable."); }
    }
}
