namespace PaymentsService.Application.DTOs;

/// <summary>
/// Входящее сообщение от <c>OrdersService</c> с запросом на оплату заказа.
/// Публикуется в очередь <c>orders.payment.requested</c>.
/// </summary>
public record OrderPaymentRequested
{
    /// <summary>Идентификатор сообщения; используется для дедупликации в Inbox.</summary>
    public Guid MessageId { get; init; }

    /// <summary>Идентификатор заказа.</summary>
    public Guid OrderId { get; init; }

    /// <summary>Идентификатор пользователя — владельца заказа и счёта.</summary>
    public Guid UserId { get; init; }

    /// <summary>Сумма к списанию.</summary>
    public decimal Amount { get; init; }

    /// <summary>Момент возникновения события (UTC).</summary>
    public DateTime OccurredAt { get; init; }
}