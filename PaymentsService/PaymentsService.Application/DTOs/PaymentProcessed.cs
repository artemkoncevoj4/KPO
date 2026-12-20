namespace PaymentsService.Application.DTOs;

/// <summary>
/// Исходящее сообщение в <c>OrdersService</c> с результатом оплаты.
/// Публикуется в очередь <c>payments.payment.processed</c>.
/// </summary>
public record PaymentProcessed
{
    /// <summary>Идентификатор сообщения; используется Orders для дедупликации в Inbox.</summary>
    public Guid MessageId { get; init; }

    /// <summary>Идентификатор заказа.</summary>
    public Guid OrderId { get; init; }

    /// <summary>Результат: <c>Success</c> или <c>Failed</c>.</summary>
    public string Result { get; init; } = null!;

    /// <summary>Причина неудачи (если <c>Failed</c>).</summary>
    public string? Reason { get; init; }

    /// <summary>Момент события (UTC).</summary>
    public DateTime OccurredAt { get; init; }
}