using Endure.Domain.Modules.Xp.Entities;

namespace Endure.Domain.Modules.Xp.Repositories;

public interface IXpAwardRepository
{
    Task<IReadOnlyList<XpAward>> ListByCampaignAsync(long campaignId, CancellationToken cancellationToken);
    Task<int> InsertAsync(IReadOnlyCollection<XpAward> awards, CancellationToken cancellationToken);
}
