using Endure.Domain.Modules.Recovery.Entities;
using Endure.Domain.Modules.Recovery.Repositories;
using Endure.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Endure.Infrastructure.Repositories.Recovery;

internal sealed class RecoveryLogRepository : IRecoveryLogRepository
{
    private readonly ApplicationDbContext _context;

    public RecoveryLogRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<RecoveryLog>> ListAsync(Guid appUserId, CancellationToken cancellationToken)
    {
        return await _context.RecoveryLogs
            .AsNoTracking()
            .Where(r => r.AppUserId == appUserId)
            .OrderByDescending(r => r.RecoveryDate)
            .ThenByDescending(r => r.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<RecoveryLog>> ListInRangeAsync(Guid appUserId, DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken)
    {
        return await _context.RecoveryLogs
            .AsNoTracking()
            .Where(r => r.AppUserId == appUserId && r.RecoveryDate >= fromDate && r.RecoveryDate <= toDate)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(RecoveryLog recoveryLog, CancellationToken cancellationToken)
    {
        await _context.RecoveryLogs.AddAsync(recoveryLog, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> DeleteAsync(long id, Guid appUserId, CancellationToken cancellationToken)
    {
        var deletedRows = await _context.RecoveryLogs
            .Where(r => r.Id == id && r.AppUserId == appUserId)
            .ExecuteDeleteAsync(cancellationToken);

        return deletedRows > 0;
    }
}
