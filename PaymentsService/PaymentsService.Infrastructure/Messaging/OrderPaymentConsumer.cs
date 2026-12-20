using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using PaymentsService.Application.DTOs;
using PaymentsService.Application.Services;
using PaymentsService.Domain.Exceptions;
namespace PaymentsService.Infrastructure.Messaging;

/// <summary>
/// Фоновый consumer очереди <c>orders.payment.requested</c>.
/// Принимает сообщения от Orders и передаёт в <see cref="ProcessOrderPaymentService"/>.
/// Использует manual ack: сообщение подтверждается только после успешной обработки.
/// </summary>
public class OrderPaymentConsumer : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqOptions _options;
    private readonly ILogger<OrderPaymentConsumer> _logger;
    private IConnection? _connection;
    private IChannel? _channel;

    public OrderPaymentConsumer(
        IServiceScopeFactory scopeFactory,
        IOptions<RabbitMqOptions> options,
        ILogger<OrderPaymentConsumer> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _options.Host,
            Port = _options.Port,
            UserName = _options.User,
            Password = _options.Password
        };

        _connection = await factory.CreateConnectionAsync(stoppingToken);
        _channel = await _connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await _channel.ExchangeDeclareAsync(
            exchange: _options.Exchange,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            cancellationToken: stoppingToken);

        await _channel.QueueDeclareAsync(
            queue: _options.OrderPaymentRequestedQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: stoppingToken);

        await _channel.QueueBindAsync(
            queue: _options.OrderPaymentRequestedQueue,
            exchange: _options.Exchange,
            routingKey: _options.OrderPaymentRequestedRoutingKey,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += async (_, ea) => await HandleAsync(ea, stoppingToken);

        await _channel.BasicConsumeAsync(
            queue: _options.OrderPaymentRequestedQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        _logger.LogInformation("OrderPaymentConsumer started. Queue: {Queue}",
            _options.OrderPaymentRequestedQueue);

        // Держим сервис до остановки
        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) { }
    }

    private async Task HandleAsync(BasicDeliverEventArgs ea, CancellationToken ct)
    {
        var body = Encoding.UTF8.GetString(ea.Body.Span);
        OrderPaymentRequested? message;
        try
        {
            message = JsonSerializer.Deserialize<OrderPaymentRequested>(body);
            if (message is null) throw new JsonException("Empty payload");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Invalid message payload: {Body}", body);
            // Некорректное сообщение — ack'аем, чтобы не зацикливаться
            await _channel!.BasicAckAsync(ea.DeliveryTag, multiple: false, ct);
            return;
        }

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<ProcessOrderPaymentService>();
            await service.HandleAsync(message, ct);

            await _channel!.BasicAckAsync(ea.DeliveryTag, multiple: false, ct);
        }
        catch (Exception ex) when (IsUniqueViolation(ex))
        {
            _logger.LogWarning(ex,
                "Order {OrderId} already processed by another consumer. Acking.",
                message.OrderId);
            await _channel!.BasicAckAsync(ea.DeliveryTag, multiple: false, ct);
        }
        catch (DomainException ex)
        {
            // Постоянная ошибка: сообщение валидное как JSON, но нарушает доменные правила
            // (например, amount <= 0). Requeue не поможет — ack'аем, чтобы не зацикливаться.
            _logger.LogError(ex,
                "Domain error while processing message {MessageId}, order {OrderId}. Acking (no requeue).",
                message.MessageId, message.OrderId);
            await _channel!.BasicAckAsync(ea.DeliveryTag, multiple: false, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to process message {MessageId}, order {OrderId}. Nack (requeue).",
                message.MessageId, message.OrderId);
            await _channel!.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true, ct);
        }
    }

    private static bool IsUniqueViolation(Exception ex)
    {
        // Postgres unique_violation = SQLSTATE 23505. Ищем по цепочке InnerException.
        for (var cur = ex; cur is not null; cur = cur.InnerException)
        {
            if (cur.GetType().Name == "PostgresException")
            {
                var sqlState = cur.GetType().GetProperty("SqlState")?.GetValue(cur) as string;
                if (sqlState == "23505") return true;
            }
        }
        return false;
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);
        if (_channel is not null) await _channel.DisposeAsync();
        if (_connection is not null) await _connection.DisposeAsync();
    }
}