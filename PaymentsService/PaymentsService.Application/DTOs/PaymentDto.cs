using PaymentsService.Domain.Entities;

namespace PaymentsService.Application.DTOs;

/// <summary>
/// Представление платежа для внешних потребителей (HTTP-ответы, события).
/// Отличается от доменной сущности <see cref="Payment"/>: не содержит поведения
/// и отдаёт статус строкой для удобства клиентов.
/// </summary>
/// <param name="Id">Идентификатор платежа.</param>
/// <param name="CustomerId">Идентификатор клиента.</param>
/// <param name="OrderId">Идентификатор заказа.</param>
/// <param name="Amount">Сумма платежа.</param>
/// <param name="Currency">Код валюты ISO 4217.</param>
/// <param name="Status">Статус платежа в виде строки (например, <c>Pending</c>).</param>
/// <param name="CreatedAt">Момент создания (UTC).</param>
/// <param name="CompletedAt">Момент завершения (UTC), если платёж завершён.</param>
public record PaymentDto(
    Guid Id,
    Guid CustomerId,
    Guid OrderId,
    decimal Amount,
    string Currency,
    string Status,
    DateTime CreatedAt,
    DateTime? CompletedAt)
{
    /// <summary>Создаёт DTO из доменной сущности.</summary>
    /// <param name="payment">Доменный платёж.</param>
    /// <returns>DTO для отдачи наружу.</returns>
    public static PaymentDto From(Payment payment) => new(
        payment.Id,
        payment.CustomerId,
        payment.OrderId,
        payment.Amount,
        payment.Currency,
        payment.Status.ToString(),
        payment.CreatedAt,
        payment.CompletedAt);
}