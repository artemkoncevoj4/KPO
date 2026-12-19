// PaymentsService.Application/Interfaces/IMessageBus.cs
namespace PaymentsService.Application.Interfaces;

public interface IMessageBus
{
    Task PublishAsync<T>(T message, CancellationToken ct = default) where T : class;
}