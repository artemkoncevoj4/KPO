namespace OrdersService.Application.Commands;

public sealed record CreateOrderCommand(
    Guid UserId,
    decimal Amount,
    string Description);

public sealed record ListOrdersQuery(
    Guid UserId,
    int Limit,
    int Offset);

public sealed record GetOrderQuery(
    Guid OrderId,
    Guid UserId);