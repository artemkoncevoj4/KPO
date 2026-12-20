using PaymentsService.Domain.Exceptions;

namespace PaymentsService.Domain.Entities;

/// <summary>
/// Запись о полученном сообщении из очереди. Ключ — <see cref="MessageId"/>:
/// повторная доставка того же сообщения от брокера (at-least-once) не приведёт
/// к повторной обработке, потому что вставка дубликата упадёт на PK.
/// </summary>
public class InboxMessage
{
    /// <summary>Идентификатор сообщения от отправителя. Первичный ключ.</summary>
    public Guid MessageId { get; private set; }

    /// <summary>Тип сообщения (например, <c>OrderPaymentRequested</c>).</summary>
    public string Type { get; private set; } = null!;

    /// <summary>Момент получения сообщения (UTC).</summary>
    public DateTime ReceivedAt { get; private set; }

    private InboxMessage() { }

    /// <summary>Создаёт запись о входящем сообщении.</summary>
    /// <param name="messageId">Идентификатор сообщения; не может быть <see cref="Guid.Empty"/>.</param>
    /// <param name="type">Тип сообщения.</param>
    public static InboxMessage Create(Guid messageId, string type)
    {
        if (messageId == Guid.Empty)
            throw new DomainException("MessageId is required.");
        if (string.IsNullOrWhiteSpace(type))
            throw new DomainException("Message type is required.");

        return new InboxMessage
        {
            MessageId = messageId,
            Type = type,
            ReceivedAt = DateTime.UtcNow
        };
    }
}