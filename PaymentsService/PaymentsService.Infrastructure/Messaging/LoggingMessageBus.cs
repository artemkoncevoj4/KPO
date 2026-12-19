using Microsoft.Extensions.Logging;
using PaymentsService.Application.Interfaces;

namespace PaymentsService.Infrastructure.Messaging;

/// <summary>
/// Заглушка <see cref="IMessageBus"/>: пишет сообщение в лог.
/// Используется до подключения реального брокера (RabbitMQ).
/// </summary>
public class LoggingMessageBus : IMessageBus
{
    private readonly ILogger<LoggingMessageBus> _logger;

    public LoggingMessageBus(ILogger<LoggingMessageBus> logger) => _logger = logger;

    public Task PublishAsync<T>(T message, CancellationToken ct = default) where T : class
    {
        _logger.LogInformation("Message published (stub): {Message}", message);
        return Task.CompletedTask;
    }
}