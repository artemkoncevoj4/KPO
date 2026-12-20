using PaymentsService.Application.DTOs;
using PaymentsService.Application.Interfaces;

namespace PaymentsService.Application.Services;

/// <summary>Сценарий: посмотреть баланс счёта пользователя.</summary>
public class GetBalanceService
{
    private readonly IAccountRepository _accounts;

    public GetBalanceService(IAccountRepository accounts) => _accounts = accounts;

    /// <summary>Возвращает баланс счёта пользователя.</summary>
    /// <param name="userId">Идентификатор пользователя (из <c>X-User-Id</c>).</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>DTO с балансом или <c>null</c>, если счёт не найден.</returns>
    public async Task<BalanceDto?> HandleAsync(Guid userId, CancellationToken ct)
    {
        var account = await _accounts.GetByUserIdAsync(userId, ct);
        return account is null ? null : new BalanceDto(account.Id, account.Balance);
    }
}