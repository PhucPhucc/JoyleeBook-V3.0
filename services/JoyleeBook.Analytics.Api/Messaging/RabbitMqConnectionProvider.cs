using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace JoyleeBook.Analytics.Api.Messaging;

/// <summary>
/// Một connection dùng chung cho publisher và consumer; mỗi bên tự mở channel riêng. Kết nối lần đầu thất bại thì lần gọi
/// sau thử lại. Client tự khôi phục connection/channel khi mất mạng; consumer tự đăng ký lại nên tắt topology recovery.
/// </summary>
public sealed class RabbitMqConnectionProvider : IAsyncDisposable
{
    private readonly IOptions<RabbitMqOptions> _options;

    public RabbitMqConnectionProvider(IOptions<RabbitMqOptions> options)
    {
        _options = options;
    }
    private readonly SemaphoreSlim _gate = new(1, 1);
    private IConnection? _connection;

    public async Task<IConnection> GetConnectionAsync(CancellationToken cancellationToken)
    {
        if (_connection is { } connection)
            return connection;

        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (_connection is not null)
                return _connection;

            var settings = _options.Value;
            var factory = new ConnectionFactory
            {
                HostName = settings.Host,
                Port = settings.Port,
                UserName = settings.Username,
                Password = settings.Password,
                VirtualHost = settings.VirtualHost,
                ClientProvidedName = "joyleebook-analytics",
                AutomaticRecoveryEnabled = true,
                TopologyRecoveryEnabled = false,
                RequestedConnectionTimeout = TimeSpan.FromSeconds(3)
            };
            _connection = await factory.CreateConnectionAsync(cancellationToken);
            return _connection;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
            await _connection.DisposeAsync();
        _gate.Dispose();
    }
}
