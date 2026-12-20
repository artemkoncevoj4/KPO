namespace OrdersService.Api.Dtos;

public sealed record OrderResponse(
    Guid Id,
    Guid UserId,
    decimal Amount,
    string? Description,
    string Status,
    DateTime CreatedAt,
    DateTime UpdatedAt);