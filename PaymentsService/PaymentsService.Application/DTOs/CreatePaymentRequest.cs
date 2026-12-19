using PaymentsService.Domain.Enums;

namespace PaymentsService.Application.DTOs;

/// <summary>
/// Запрос на создание платежа. Приходит из слоя Api (тело HTTP-запроса).
/// </summary>
/// <param name="CustomerId">Идентификатор клиента.</param>
/// <param name="OrderId">Идентификатор заказа в сервисе заказов.</param>
/// <param name="Amount">Сумма платежа; должна быть положительной.</param>
/// <param name="Currency">Код валюты ISO 4217 (три буквы).</param>
/// <param name="Method">Способ оплаты.</param>
public record CreatePaymentRequest(
    Guid CustomerId,
    Guid OrderId,
    decimal Amount,
    string Currency,
    PaymentMethod Method);