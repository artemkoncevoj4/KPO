using Microsoft.EntityFrameworkCore;
using PaymentsService.Application.Interfaces;
using PaymentsService.Domain.Entities;

namespace PaymentsService.Infrastructure.Persistence.Repositories;

public class InboxRepository : IInboxRepository
{
    private readonly PaymentsDbContext _context;

    public InboxRepository(PaymentsDbContext context) => _context = context;

    public async Task AddAsync(InboxMessage message, CancellationToken ct = default)
        => await _context.InboxMessages.AddAsync(message, ct);

    public Task<bool> ExistsAsync(Guid messageId, CancellationToken ct = default)
        => _context.InboxMessages.AnyAsync(i => i.MessageId == messageId, ct);
}