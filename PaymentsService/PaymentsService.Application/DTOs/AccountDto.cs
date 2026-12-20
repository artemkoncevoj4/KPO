using PaymentsService.Domain.Entities;

namespace PaymentsService.Application.DTOs;

/// <summary>Представление счёта для внешних потребителей.</summary>
/// <param name="Id">Идентификатор счёта.</param>
/// <param name="UserId">Идентификатор владельца.</param>
/// <param name="Balance">Текущий баланс.</param>
/// <param name="CreatedAt">Момент создания (UTC).</param>
public record AccountDto(Guid Id, Guid UserId, decimal Balance, DateTime CreatedAt)
{
    /// <summary>Создаёт DTO из доменной сущности.</summary>
    public static AccountDto From(Account account) => new(
        account.Id, account.UserId, account.Balance, account.CreatedAt);
}