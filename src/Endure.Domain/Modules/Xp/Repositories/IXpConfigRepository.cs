using Endure.Domain.Modules.Xp.Entities;

namespace Endure.Domain.Modules.Xp.Repositories;

public interface IXpConfigRepository
{
    Task<XpConfig> GetAsync(CancellationToken cancellationToken);
}
