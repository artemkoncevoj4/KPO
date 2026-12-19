using OrdersService.Application.Commands;
using OrdersService.Application.Dtos;
using OrdersService.Application.Ports;
using OrdersService.Domain.Exceptions;

namespace OrdersService.Application.UseCases;

public sealed class GetOrderUseCase
{
    private readonly IOrderRepository _orders;

    public GetOrderUseCase(IOrderRepository orders) => _orders = orders;

    public async Task<OrderDto> ExecuteAsync(GetOrderQuery query, CancellationToken ct)
    {
        var order = await _orders.GetByIdAsync(query.OrderId, ct)
                    ?? throw new OrderNotFoundException(query.OrderId);

        if (order.UserId != query.UserId)
            throw new OrderNotFoundException(query.OrderId);

        return order.ToDto();
    }
}