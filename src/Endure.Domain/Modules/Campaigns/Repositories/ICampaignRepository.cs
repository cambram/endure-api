using Endure.Domain.Modules.Campaigns.Entities;

namespace Endure.Domain.Modules.Campaigns.Repositories;

public interface ICampaignRepository
{
    Task<Campaign?> GetByIdAsync(long id, Guid appUserId, CancellationToken cancellationToken);
    Task AddAsync(Campaign campaign, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
