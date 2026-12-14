using Endure.Domain.Modules.Recovery.Entities;

namespace Endure.Domain.Modules.Recovery.Repositories;

public interface IRecoveryLogRepository
{
    Task<IReadOnlyList<RecoveryLog>> ListAsync(Guid appUserId, CancellationToken cancellationToken);
    Task<IReadOnlyList<RecoveryLog>> ListInRangeAsync(Guid appUserId, DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken);
    Task AddAsync(RecoveryLog recoveryLog, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(long id, Guid appUserId, CancellationToken cancellationToken);
}
