namespace OrdersService.Application.Ports;

public interface IIdGenerator
{
    Guid NewId();
}