using OrdersService.Api.Dtos;
using OrdersService.Application.Dtos;

namespace OrdersService.Api.Dtos;

internal static class OrderResponseMapper
{
    public static OrderResponse ToResponse(this OrderDto dto) => new(
        dto.Id, dto.UserId, dto.Amount, dto.Description,
        dto.Status, dto.CreatedAt, dto.UpdatedAt);
}