using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace OrdersService.Infrastructure.MessageBroker;

/// <summary>Тонкая обёртка над RabbitMQ для публикации в exchange.</summary>
public interface IRabbitMqPublisher
{
    Task PublishAsync(string routingKey, string payload, CancellationToken ct = default);
}

/// <summary>
/// Singleton-публикатор: держит одно соединение и один канал.
/// Переподключается автоматически, если канал закрылся.
/// </summary>
public sealed class RabbitMqPublisher : IRabbitMqPublisher, IAsyncDisposable
{
    private readonly RabbitMqOptions _options;
    private readonly ILogger<RabbitMqPublisher> _logger;
    private readonly SemaphoreSlim _lock = new(1, 1);

    private IConnection? _connection;
    private IChannel? _channel;

    public RabbitMqPublisher(IOptions<RabbitMqOptions> options, ILogger<RabbitMqPublisher> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    private async Task EnsureConnectedAsync(CancellationToken ct)
    {
        if (_channel is not null && _channel.IsOpen) return;

        await _lock.WaitAsync(ct);
        try
        {
            if (_channel is not null && _channel.IsOpen) return;

            var factory = new ConnectionFactory
            {
                HostName = _options.Host,
                Port = _options.Port,
                UserName = _options.User,
                Password = _options.Password,
                AutomaticRecoveryEnabled = true
            };

            _connection = await factory.CreateConnectionAsync(ct);
            _channel = await _connection.CreateChannelAsync(cancellationToken: ct);

            await _channel.ExchangeDeclareAsync(
                exchange: _options.Exchange,
                type: ExchangeType.Topic,
                durable: true,
                autoDelete: false,
                cancellationToken: ct);

            _logger.LogInformation(
                "Connected to RabbitMQ {Host}:{Port}, exchange='{Exchange}'",
                _options.Host, _options.Port, _options.Exchange);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task PublishAsync(string routingKey, string payload, CancellationToken ct = default)
    {
        await EnsureConnectedAsync(ct);

        var body = Encoding.UTF8.GetBytes(payload);
        var props = new BasicProperties
        {
            Persistent = true,
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent
        };

        await _channel!.BasicPublishAsync(
            exchange: _options.Exchange,
            routingKey: routingKey,
            mandatory: false,
            basicProperties: props,
            body: body,
            cancellationToken: ct);
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null) await _channel.DisposeAsync();
        if (_connection is not null) await _connection.DisposeAsync();
        _lock.Dispose();
    }
}