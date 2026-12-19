using Microsoft.EntityFrameworkCore;
using PaymentsService.Application.Interfaces;
using PaymentsService.Domain.Entities;

namespace PaymentsService.Infrastructure.Persistence.Repositories;

/// <summary>
/// Реализация <see cref="IPaymentRepository"/> поверх EF Core и PostgreSQL.
/// </summary>
public class PaymentRepository : IPaymentRepository
{
    private readonly PaymentsDbContext _context;

    public PaymentRepository(PaymentsDbContext context) => _context = context;

    public async Task AddAsync(Payment payment, CancellationToken ct = default)
        => await _context.Payments.AddAsync(payment, ct);

    public async Task<Payment?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _context.Payments.FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task UpdateAsync(Payment payment, CancellationToken ct = default)
    {
        // EF Core уже отслеживает сущность, полученную из этого же контекста.
        // Явный Update нужен только если сущность пришла извне (detached).
        _context.Payments.Update(payment);
        return Task.CompletedTask;
    }
}