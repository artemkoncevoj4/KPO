using Microsoft.AspNetCore.Mvc;
using PaymentsService.Application.DTOs;
using PaymentsService.Application.Services;

namespace PaymentsService.Api.Controllers;

/// <summary>HTTP-эндпоинты для работы со счётом пользователя.</summary>
[ApiController]
[Route("api/accounts")]
public class AccountsController : ControllerBase
{
    private readonly CreateAccountService _createService;
    private readonly DepositService _depositService;
    private readonly GetBalanceService _getBalanceService;

    public AccountsController(
        CreateAccountService createService,
        DepositService depositService,
        GetBalanceService getBalanceService)
    {
        _createService = createService;
        _depositService = depositService;
        _getBalanceService = getBalanceService;
    }

    /// <summary>Создаёт счёт для пользователя из заголовка <c>X-User-Id</c>.</summary>
    /// <param name="userId">Идентификатор пользователя, переданный в <c>X-User-Id</c>.</param>
    /// <param name="ct">Токен отмены.</param>
    [HttpPost]
    [ProducesResponseType(typeof(AccountDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AccountDto>> Create(
        [FromHeader(Name = "X-User-Id")] Guid userId,
        CancellationToken ct)
    {
        var dto = await _createService.HandleAsync(userId, ct);
        return CreatedAtAction(nameof(GetBalance), null, dto);
    }

    /// <summary>Пополняет счёт пользователя на указанную сумму.</summary>
    [HttpPost("deposit")]
    [ProducesResponseType(typeof(BalanceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BalanceDto>> Deposit(
        [FromHeader(Name = "X-User-Id")] Guid userId,
        [FromBody] DepositRequest request,
        CancellationToken ct)
        => Ok(await _depositService.HandleAsync(userId, request.Amount, ct));

    /// <summary>Возвращает текущий баланс счёта пользователя.</summary>
    [HttpGet("balance")]
    [ProducesResponseType(typeof(BalanceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BalanceDto>> GetBalance(
        [FromHeader(Name = "X-User-Id")] Guid userId,
        CancellationToken ct)
    {
        var dto = await _getBalanceService.HandleAsync(userId, ct);
        return dto is null ? NotFound() : Ok(dto);
    }
}