using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OrdersService.Infrastructure.Persistence;

namespace OrdersService.Infrastructure.MessageBroker;

/// <summary>
/// Фоновый процесс: читает неопубликованные записи из outbox_messages
/// и шлёт их в RabbitMQ. После успешной публикации ставит PublishedAt.
/// </summary>
public sealed class OutboxPublisher : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IRabbitMqPublisher _publisher;
    private readonly ILogger<OutboxPublisher> _logger;

    private readonly TimeSpan _interval = TimeSpan.FromSeconds(2);
    private const int BatchSize = 50;

    public OutboxPublisher(
        IServiceScopeFactory scopeFactory,
        IRabbitMqPublisher publisher,
        ILogger<OutboxPublisher> logger)
    {
        _scopeFactory = scopeFactory;
        _publisher = publisher;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("OutboxPublisher started.");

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

            try
            {
                await Task.Delay(_interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task ProcessBatchAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();

        var pending = await db.Outbox
            .Where(m => m.PublishedAt == null)
            .OrderBy(m => m.ArrivedAt)
            .Take(BatchSize)
            .ToListAsync(ct);

        if (pending.Count == 0) return;

        foreach (var msg in pending)
        {
            try
            {
                // Type уже равен routing key: "orders.payment.requested"
                await _publisher.PublishAsync(msg.Type, msg.Payload, ct);
                msg.PublishedAt = DateTime.UtcNow;
            }
            catch (Exception ex)
            {
                msg.RetryCount++;
                msg.LastError = Truncate(ex.Message, 1000);

                _logger.LogWarning(ex,
                    "Failed to publish outbox message {MessageId}, retry #{Retry}",
                    msg.MessageId, msg.RetryCount);
            }
        }

        await db.SaveChangesAsync(ct);

        var published = pending.Count(m => m.PublishedAt != null);
        _logger.LogInformation(
            "OutboxPublisher: batch processed — {Published}/{Total} published.",
            published, pending.Count);
    }

    private static string Truncate(string s, int max) =>
        s.Length <= max ? s : s[..max];
}