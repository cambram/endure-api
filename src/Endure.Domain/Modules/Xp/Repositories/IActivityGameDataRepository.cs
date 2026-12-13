namespace Endure.Domain.Modules.Xp.Repositories;

public interface IActivityGameDataRepository
{
    Task<int?> GetRollAsync(long activityId, CancellationToken cancellationToken);
    Task<int> SaveRollAsync(long activityId, int d20Roll, bool rolledWithAdvantage, CancellationToken cancellationToken);
}
