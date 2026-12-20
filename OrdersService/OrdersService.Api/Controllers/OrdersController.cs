using Microsoft.AspNetCore.Mvc;
using OrdersService.Application.Commands;
using OrdersService.Application.UseCases;
using OrdersService.Api.Dtos;
using OrdersService.Api.Extensions;

namespace OrdersService.Api.Controllers;

[ApiController]
[Route("orders")]
[Produces("application/json")]
public sealed class OrdersController : ControllerBase
{
    private readonly CreateOrderUseCase _create;
    private readonly ListOrdersUseCase _list;
    private readonly GetOrderUseCase _get;

    public OrdersController(
        CreateOrderUseCase create,
        ListOrdersUseCase list,
        GetOrderUseCase get)
    {
        _create = create;
        _list = list;
        _get = get;
    }

    /// <summary>Создать заказ. Возвращает 201 + заказ в статусе NEW.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<OrderResponse>> Create(
        [FromBody] CreateOrderRequest body,
        CancellationToken ct)
    {
        var cmd = new CreateOrderCommand(
            UserId:      HttpContext.GetUserId(),
            Amount:      body.Amount,
            Description: body.Description);

        var order = await _create.ExecuteAsync(cmd, ct);
        return CreatedAtAction(nameof(Get), new { id = order.Id }, order.ToResponse());
    }

    /// <summary>Список заказов текущего пользователя с пагинацией.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<OrderResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OrderResponse>>> List(
        [FromQuery] int limit  = 20,
        [FromQuery] int offset = 0,
        CancellationToken ct = default)
    {
        var items = await _list.ExecuteAsync(
            new ListOrdersQuery(HttpContext.GetUserId(), limit, offset), ct);

        return Ok(items.Select(x => x.ToResponse()).ToList());
    }

    /// <summary>Статус отдельного заказа.</summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderResponse>> Get(
        Guid id,
        CancellationToken ct)
    {
        var order = await _get.ExecuteAsync(
            new GetOrderQuery(id, HttpContext.GetUserId()), ct);

        return Ok(order.ToResponse());
    }
}