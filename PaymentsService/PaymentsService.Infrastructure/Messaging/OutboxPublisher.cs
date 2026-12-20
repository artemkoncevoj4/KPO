using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PaymentsService.Infrastructure.Persistence;

namespace PaymentsService.Infrastructure.Messaging;

/// <summary>
/// Фоновый процесс: периодически читает неопубликованные <c>OutboxMessage</c>
/// и публикует их в RabbitMQ. После успешной публикации помечает как processed.
/// </summary>
public class OutboxPublisher : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IRabbitMqPublisher _publisher;
    private readonly RabbitMqOptions _options;
    private readonly ILogger<OutboxPublisher> _logger;
    private readonly TimeSpan _interval = TimeSpan.FromSeconds(2);

    public OutboxPublisher(
        IServiceScopeFactory scopeFactory,
        IRabbitMqPublisher publisher,
        IOptions<RabbitMqOptions> options,
        ILogger<OutboxPublisher> logger)
    {
        _scopeFactory = scopeFactory;
        _publisher = publisher;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessBatchAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "OutboxPublisher iteration failed.");
            }
            await Task.Delay(_interval, stoppingToken);
        }
    }

    private async Task ProcessBatchAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();

        var pending = await db.OutboxMessages
            .Where(m => m.ProcessedAt == null)
            .OrderBy(m => m.CreatedAt)
            .Take(50)
            .ToListAsync(ct);

        foreach (var msg in pending)
        {
            try
            {
                // Routing key выбираем по типу сообщения
                var routingKey = msg.Type == nameof(PaymentProcessedMessage)
                    ? _options.PaymentProcessedRoutingKey
                    : _options.PaymentProcessedRoutingKey;

                await _publisher.PublishAsync(routingKey, msg.Payload, ct);
                msg.MarkProcessed();
            }
            catch (Exception ex)
            {
                msg.IncrementRetry();
                _logger.LogWarning(ex,
                    "Failed to publish outbox message {Id}, retry {Retry}",
                    msg.Id, msg.RetryCount);
            }
        }

        if (pending.Count > 0)
            await db.SaveChangesAsync(ct);
    }

    // Dummy marker for routing key selection (в реальном проекте — отдельный enum/таблица типов)
    private sealed class PaymentProcessedMessage;
}