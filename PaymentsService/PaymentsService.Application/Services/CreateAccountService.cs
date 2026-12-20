using PaymentsService.Application.DTOs;
using PaymentsService.Application.Interfaces;
using PaymentsService.Domain.Entities;
using PaymentsService.Domain.Exceptions;

namespace PaymentsService.Application.Services;

/// <summary>Сценарий: создать счёт для пользователя.</summary>
public class CreateAccountService
{
    private readonly IAccountRepository _accounts;
    private readonly IUnitOfWork _unitOfWork;

    public CreateAccountService(IAccountRepository accounts, IUnitOfWork unitOfWork)
    {
        _accounts = accounts;
        _unitOfWork = unitOfWork;
    }

    /// <summary>Создаёт счёт для указанного пользователя.</summary>
    /// <param name="userId">Идентификатор пользователя (из <c>X-User-Id</c>).</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>DTO созданного счёта.</returns>
    /// <exception cref="DomainException">Если у пользователя уже есть счёт.</exception>
    public async Task<AccountDto> HandleAsync(Guid userId, CancellationToken ct)
    {
        if (await _accounts.ExistsByUserIdAsync(userId, ct))
            throw new DomainException($"Account for user {userId} already exists.");

        var account = Account.Create(userId);

        await _accounts.AddAsync(account, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return AccountDto.From(account);
    }
}