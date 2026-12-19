// PaymentsService.Application/Interfaces/IUnitOfWork.cs
namespace PaymentsService.Application.Interfaces;

public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct = default);
}