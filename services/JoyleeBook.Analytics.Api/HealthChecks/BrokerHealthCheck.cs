using JoyleeBook.Analytics.Api.Messaging;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace JoyleeBook.Analytics.Api.HealthChecks;

/// <summary>Endpoint ghi nhận tương tác cần broker, nên broker là một điều kiện của readiness.</summary>
public sealed class BrokerHealthCheck : IHealthCheck
{
    private readonly RabbitMqConnectionProvider _connections;

    public BrokerHealthCheck(RabbitMqConnectionProvider connections)
    {
        _connections = connections;
    }
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var connection = await _connections.GetConnectionAsync(cancellationToken);
            return connection.IsOpen
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("Message broker unavailable.");
        }
        catch (Exception) { return HealthCheckResult.Unhealthy("Message broker unavailable."); }
    }
}
