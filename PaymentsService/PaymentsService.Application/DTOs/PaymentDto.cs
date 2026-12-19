// PaymentsService.Application/DTOs/PaymentDto.cs
using PaymentsService.Domain.Entities;

namespace PaymentsService.Application.DTOs;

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