using Endure.Domain.Modules.Activities.Entities;

namespace Endure.Application.Common.Contracts;

public interface IStravaActivityClient
{
    Task<IReadOnlyList<StravaActivity>> GetActivitiesAsync(
        string accessToken,
        long afterEpochSeconds,
        long beforeEpochSeconds,
        int page,
        int perPage,
        CancellationToken cancellationToken);
}
