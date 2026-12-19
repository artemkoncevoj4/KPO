// PaymentsService.Application/Interfaces/IPaymentRepository.cs
using PaymentsService.Domain.Entities;

namespace PaymentsService.Application.Interfaces;

public interface IPaymentRepository
{
    Task AddAsync(Payment payment, CancellationToken ct = default);
    Task<Payment?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task UpdateAsync(Payment payment, CancellationToken ct = default);
}