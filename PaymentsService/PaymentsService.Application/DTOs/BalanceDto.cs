namespace PaymentsService.Application.DTOs;

/// <summary>Ответ на запрос баланса счёта.</summary>
/// <param name="AccountId">Идентификатор счёта.</param>
/// <param name="Balance">Текущий баланс.</param>
public record BalanceDto(Guid AccountId, decimal Balance);