using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Endure.Infrastructure.Persistence.Configuration.Campaigns;

public sealed class RaceDemandsComparer : ValueComparer<Dictionary<string, decimal>>
{
    public RaceDemandsComparer()
        : base(
            (left, right) => left!.Count == right!.Count && !left.Except(right).Any(),
            demands => demands.Aggregate(0, (hash, demand) => hash ^ HashCode.Combine(demand.Key, demand.Value)),
            demands => new Dictionary<string, decimal>(demands))
    {
    }
}
