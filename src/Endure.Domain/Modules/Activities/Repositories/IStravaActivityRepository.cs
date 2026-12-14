using Endure.Domain.Modules.Activities.Entities;

namespace Endure.Domain.Modules.Activities.Repositories;

public interface IStravaActivityRepository
{
    Task<IReadOnlyList<StravaActivity>> ListInWindowAsync(Guid appUserId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken);
    Task<StravaActivity?> GetByIdAsync(long id, Guid appUserId, CancellationToken cancellationToken);
    Task UpsertAsync(IReadOnlyCollection<StravaActivity> activities, CancellationToken cancellationToken);
}
