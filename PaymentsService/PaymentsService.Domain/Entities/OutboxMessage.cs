using PaymentsService.Domain.Exceptions;

namespace PaymentsService.Domain.Entities;

/// <summary>
/// Исходящее сообщение, ожидающее публикации в брокер.
/// Пишется в БД в одной транзакции с бизнес-изменением; отдельный фоновый
/// процесс (<c>OutboxPublisher</c>) читает таблицу и публикует в RabbitMQ.
/// Это гарантирует, что событие не потеряется, даже если брокер недоступен
/// в момент бизнес-операции.
/// </summary>
public class OutboxMessage
{
    /// <summary>Идентификатор сообщения.</summary>
    public Guid Id { get; private set; }

    /// <summary>Тип сообщения (например, <c>PaymentProcessed</c>).</summary>
    public string Type { get; private set; } = null!;

    /// <summary>Тело сообщения в JSON.</summary>
    public string Payload { get; private set; } = null!;

    /// <summary>Момент создания (UTC).</summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>Момент успешной публикации (UTC). <c>null</c> — ещё не опубликовано.</summary>
    public DateTime? ProcessedAt { get; private set; }

    /// <summary>Количество неудачных попыток публикации.</summary>
    public int RetryCount { get; private set; }

    private OutboxMessage() { }

    /// <summary>Создаёт новое исходящее сообщение.</summary>
    /// <param name="type">Тип сообщения.</param>
    /// <param name="payload">Тело сообщения в JSON.</param>
    public static OutboxMessage Create(string type, string payload)
    {
        if (string.IsNullOrWhiteSpace(type))
            throw new DomainException("Outbox message type is required.");
        if (string.IsNullOrWhiteSpace(payload))
            throw new DomainException("Outbox payload is required.");

        return new OutboxMessage
        {
            Id = Guid.NewGuid(),
            Type = type,
            Payload = payload,
            CreatedAt = DateTime.UtcNow
        };
    }

    /// <summary>Помечает сообщение как успешно опубликованное.</summary>
    public void MarkProcessed()
    {
        if (ProcessedAt is not null)
            throw new DomainException("Outbox message already processed.");

        ProcessedAt = DateTime.UtcNow;
    }

    /// <summary>Увеличивает счётчик неудачных попыток публикации.</summary>
    public void IncrementRetry() => RetryCount++;
}