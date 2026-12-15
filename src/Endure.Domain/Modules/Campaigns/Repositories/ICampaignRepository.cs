using Endure.Domain.Modules.Campaigns.Entities;

namespace Endure.Domain.Modules.Campaigns.Repositories;

public interface ICampaignRepository
{
    Task<Campaign?> GetByIdAsync(long id, Guid appUserId, CancellationToken cancellationToken);
    Task<Campaign?> GetActiveAsync(Guid appUserId, DateOnly today, CancellationToken cancellationToken);
    Task<Campaign?> GetLatestEndedAsync(Guid appUserId, DateOnly today, CancellationToken cancellationToken);
    Task<IReadOnlyList<Campaign>> ListAsync(Guid appUserId, CancellationToken cancellationToken);
    Task<bool> HasOverlapAsync(Guid appUserId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken);
    Task AddAsync(Campaign campaign, CancellationToken cancellationToken);
    Task<bool> TrySpendPredictionTokenAsync(Campaign campaign, string demandKey, decimal value, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
