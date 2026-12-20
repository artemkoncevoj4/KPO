namespace PaymentsService.Application.DTOs;

/// <summary>Запрос на пополнение счёта.</summary>
/// <param name="Amount">Сумма пополнения; должна быть положительной.</param>
public record DepositRequest(decimal Amount);