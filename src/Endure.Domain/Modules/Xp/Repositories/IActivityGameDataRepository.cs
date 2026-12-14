using Endure.Domain.Modules.Xp.Entities;

namespace Endure.Domain.Modules.Xp.Repositories;

public interface IActivityGameDataRepository
{
    Task<int?> GetRollAsync(long activityId, CancellationToken cancellationToken);
    Task<IReadOnlyDictionary<long, ActivityGameData>> GetRollsAsync(IReadOnlyCollection<long> activityIds, CancellationToken cancellationToken);
    Task<int> SaveRollAsync(long activityId, int d20Roll, int? d20DroppedRoll, CancellationToken cancellationToken);
}
