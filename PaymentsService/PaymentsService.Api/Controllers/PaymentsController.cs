using Microsoft.AspNetCore.Mvc;
using PaymentsService.Application.DTOs;
using PaymentsService.Application.Services;

namespace PaymentsService.Api.Controllers;

/// <summary>HTTP-эндпоинты для работы с платежами.</summary>
[ApiController]
[Route("api/payments")]
public class PaymentsController : ControllerBase
{
    private readonly CreatePaymentService _createService;
    private readonly GetPaymentByIdService _getService;
    private readonly ProcessPaymentService _processService;
    private readonly CompletePaymentService _completeService;

    public PaymentsController(
        CreatePaymentService createService,
        GetPaymentByIdService getService,
        ProcessPaymentService processService,
        CompletePaymentService completeService)
    {
        _createService = createService;
        _getService = getService;
        _processService = processService;
        _completeService = completeService;
    }

    /// <summary>Создаёт новый платёж в статусе Pending.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(PaymentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaymentDto>> Create(
        [FromBody] CreatePaymentRequest request, CancellationToken ct)
    {
        var dto = await _createService.HandleAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
    }

    /// <summary>Возвращает платёж по идентификатору.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(PaymentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PaymentDto>> GetById(Guid id, CancellationToken ct)
    {
        var dto = await _getService.HandleAsync(id, ct);
        return dto is null ? NotFound() : Ok(dto);
    }

    /// <summary>Переводит платёж в статус Processing.</summary>
    [HttpPost("{id:guid}/process")]
    [ProducesResponseType(typeof(PaymentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PaymentDto>> Process(Guid id, CancellationToken ct)
        => Ok(await _processService.HandleAsync(id, ct));

    /// <summary>Завершает платёж — переводит в статус Completed.</summary>
    [HttpPost("{id:guid}/complete")]
    [ProducesResponseType(typeof(PaymentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PaymentDto>> Complete(
        Guid id, [FromBody] CompletePaymentRequest request, CancellationToken ct)
        => Ok(await _completeService.HandleAsync(id, request.ExternalTransactionId, ct));
}