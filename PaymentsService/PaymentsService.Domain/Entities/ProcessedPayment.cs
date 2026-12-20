using PaymentsService.Domain.Enums;
using PaymentsService.Domain.Exceptions;

namespace PaymentsService.Domain.Entities;

/// <summary>
/// Факт обработки запроса на оплату заказа. <see cref="OrderId"/> уникален:
/// повторное сообщение с тем же заказом (даже с другим <c>messageId</c>)
/// не приведёт к повторному списанию.
/// </summary>
public class ProcessedPayment
{
    /// <summary>Идентификатор записи.</summary>
    public Guid Id { get; private set; }

    /// <summary>Идентификатор заказа. Уникальный индекс в БД.</summary>
    public Guid OrderId { get; private set; }

    /// <summary>Идентификатор счёта, с которого пытались списать (или <see cref="Guid.Empty"/>, если счёт не найден).</summary>
    public Guid AccountId { get; private set; }

    /// <summary>Сумма, которую пытались списать.</summary>
    public decimal Amount { get; private set; }

    /// <summary>Результат обработки: <see cref="PaymentResult.Success"/> или <see cref="PaymentResult.Failed"/>.</summary>
    public PaymentResult Result { get; private set; }

    /// <summary>Причина неудачи, если <see cref="Result"/> = <see cref="PaymentResult.Failed"/>.</summary>
    public string? FailureReason { get; private set; }

    /// <summary>Момент обработки (UTC).</summary>
    public DateTime ProcessedAt { get; private set; }

    private ProcessedPayment() { }

    /// <summary>Создаёт запись об успешной оплате.</summary>
    public static ProcessedPayment Success(Guid orderId, Guid accountId, decimal amount)
    {
        if (orderId == Guid.Empty)
            throw new DomainException("OrderId is required.");
        if (accountId == Guid.Empty)
            throw new DomainException("AccountId is required.");
        if (amount <= 0)
            throw new DomainException("Amount must be positive.");

        return new ProcessedPayment
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            AccountId = accountId,
            Amount = amount,
            Result = PaymentResult.Success,
            ProcessedAt = DateTime.UtcNow
        };
    }

    /// <summary>Создаёт запись о неуспешной оплате с указанием причины.</summary>
    public static ProcessedPayment Failed(Guid orderId, Guid accountId, decimal amount, string reason)
    {
        if (orderId == Guid.Empty)
            throw new DomainException("OrderId is required.");
        if (amount <= 0)
            throw new DomainException("Amount must be positive.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("Failure reason is required.");

        return new ProcessedPayment
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            AccountId = accountId,
            Amount = amount,
            Result = PaymentResult.Failed,
            FailureReason = reason,
            ProcessedAt = DateTime.UtcNow
        };
    }
}