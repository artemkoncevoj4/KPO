using OrdersService.Application.Commands;
using OrdersService.Application.Dtos;
using OrdersService.Application.Ports;

namespace OrdersService.Application.UseCases;

public sealed class ListOrdersUseCase
{
    private readonly IOrderRepository _orders;

    public ListOrdersUseCase(IOrderRepository orders) => _orders = orders;

    public async Task<IReadOnlyList<OrderDto>> ExecuteAsync(ListOrdersQuery query, CancellationToken ct)
    {
        var limit  = Math.Clamp(query.Limit, 1, 100);
        var offset = Math.Max(query.Offset, 0);

        var orders = await _orders.ListByUserAsync(query.UserId, limit, offset, ct);
        return orders.Select(o => o.ToDto()).ToList();
    }
}