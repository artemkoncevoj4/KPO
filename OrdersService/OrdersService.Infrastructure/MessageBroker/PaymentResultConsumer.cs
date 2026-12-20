using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrdersService.Application.PaymentContract;
using OrdersService.Application.UseCases;
using OrdersService.Domain.Exceptions;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace OrdersService.Infrastructure.MessageBroker;

/// <summary>
/// Фоновый consumer очереди <c>payments.payment.processed</c>.
/// Принимает результат оплаты от Payments и применяет к заказу
/// (FINISHED / CANCELLED). Manual ack: сообщение подтверждается только после успешной обработки.
/// </summary>
public sealed class PaymentResultConsumer : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqOptions _options;
    private readonly ILogger<PaymentResultConsumer> _logger;

    private IConnection? _connection;
    private IChannel? _channel;

    public PaymentResultConsumer(
        IServiceScopeFactory scopeFactory,
        IOptions<RabbitMqOptions> options,
        ILogger<PaymentResultConsumer> logger)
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
            Password = _options.Password,
            AutomaticRecoveryEnabled = true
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
            queue: _options.PaymentResultQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: stoppingToken);

        await _channel.QueueBindAsync(
            queue: _options.PaymentResultQueue,
            exchange: _options.Exchange,
            routingKey: _options.PaymentResultRoutingKey,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += async (_, ea) => await HandleAsync(ea, stoppingToken);

        await _channel.BasicConsumeAsync(
            queue: _options.PaymentResultQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        _logger.LogInformation(
            "PaymentResultConsumer started. Queue: {Queue}", _options.PaymentResultQueue);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) { }
    }

    private async Task HandleAsync(BasicDeliverEventArgs ea, CancellationToken ct)
    {
        var body = Encoding.UTF8.GetString(ea.Body.Span);

        PaymentResult? payload;
        try
        {
            payload = JsonSerializer.Deserialize<PaymentResult>(body);
            if (payload is null) throw new JsonException("Empty payload");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Invalid PaymentResult payload: {Body}", body);
            // Битый JSON — ack, чтобы не зацикливаться
            await _channel!.BasicAckAsync(ea.DeliveryTag, multiple: false, ct);
            return;
        }

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var useCase = scope.ServiceProvider
                .GetRequiredService<ProcessPaymentResultUseCase>();

            await useCase.ExecuteAsync(payload, ct);

            await _channel!.BasicAckAsync(ea.DeliveryTag, multiple: false, ct);

            _logger.LogInformation(
                "PaymentResult processed: order {OrderId}, result={Result}",
                payload.OrderId, payload.Result);
        }
        catch (DomainException ex)
        {
            // Постоянная ошибка (StatusConflictException, OrderNotFoundException):
            // retry не поможет — ack'аем, чтобы не было requeue-цикла.
            _logger.LogWarning(ex,
                "Permanent domain error for order {OrderId}. Acking without retry.",
                payload.OrderId);
            await _channel!.BasicAckAsync(ea.DeliveryTag, multiple: false, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Transient error processing PaymentResult for order {OrderId}. Nack (requeue).",
                payload.OrderId);
            await _channel!.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true, ct);
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);
        if (_channel is not null) await _channel.DisposeAsync();
        if (_connection is not null) await _connection.DisposeAsync();
    }
}