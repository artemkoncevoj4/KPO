using OrdersService.Domain.Entities;

namespace OrdersService.Application.Dtos;

internal static class OrderMapper
{
    public static OrderDto ToDto(this Order order) => new(
        order.Id, order.UserId, order.Amount, order.Description,
        order.Status.ToString(),
        order.CreatedAt, order.UpdatedAt);
}