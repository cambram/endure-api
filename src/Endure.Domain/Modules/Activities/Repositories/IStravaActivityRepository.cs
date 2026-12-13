using Endure.Domain.Modules.Activities.Entities;

namespace Endure.Domain.Modules.Activities.Repositories;

public interface IStravaActivityRepository
{
    Task UpsertAsync(IReadOnlyCollection<StravaActivity> activities, CancellationToken cancellationToken);
}
