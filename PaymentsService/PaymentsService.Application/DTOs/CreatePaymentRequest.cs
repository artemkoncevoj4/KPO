// PaymentsService.Application/DTOs/CreatePaymentRequest.cs
using PaymentsService.Domain.Enums;

namespace PaymentsService.Application.DTOs;

public record CreatePaymentRequest(
    Guid CustomerId,
    Guid OrderId,
    decimal Amount,
    string Currency,
    PaymentMethod Method);