using OrdersService.Application.Ports;

namespace OrdersService.Infrastructure.Ids;

public sealed class GuidIdGenerator : IIdGenerator
{
    public Guid NewId() => Guid.NewGuid();
}