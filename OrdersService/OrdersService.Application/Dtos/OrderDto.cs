namespace OrdersService.Application.Dtos;

public sealed record OrderDto(
    Guid Id,
    Guid UserId,
    decimal Amount,
    string? Description,
    string Status,
    DateTime CreatedAt,
    DateTime UpdatedAt);