using Endure.Domain.Modules.Xp.Entities;

namespace Endure.Domain.Modules.Xp.Repositories;

public interface IXpAwardRepository
{
    Task<int> InsertAsync(IReadOnlyCollection<XpAward> awards, CancellationToken cancellationToken);
}
