using Endure.Application.Modules.ContentPacks;
using Endure.Domain.Modules.Activities.Entities;
using Endure.Domain.Modules.Xp.Entities;

namespace Endure.Application.Modules.Xp;

internal static class BrickXp
{
    private static readonly TimeSpan MaxGap = TimeSpan.FromMinutes(20);

    private static readonly HashSet<string> RideSportTypes =
    [
        "Ride",
        "MountainBikeRide",
        "GravelRide",
        "VirtualRide"
    ];

    internal static ILookup<long, StatEarning> Compute(IReadOnlyList<StravaActivity> activities, ContentPack contentPack, XpConfig xpConfig, IReadOnlyDictionary<long, bool> recoveryOverrides)
    {
        var earnings = new List<(long ActivityId, StatEarning Earning)>();

        foreach (var xpRule in contentPack.XpRules)
        {
            if (xpRule.Kind != XpRuleKind.Brick)
            {
                continue;
            }

            var rides = activities
                .Where(a => RideSportTypes.Contains(a.SportType) && !ActivityClassifier.IsRecovery(a, xpConfig, recoveryOverrides))
                .ToList();

            var runs = activities
                .Where(a => xpRule.SportTypes.Contains(a.SportType) && !ActivityClassifier.IsRecovery(a, xpConfig, recoveryOverrides));

            foreach (var run in runs)
            {
                if (rides.Any(r => IsBrick(r, run)))
                {
                    var earning = new StatEarning
                    {
                        Stat = new StatKey(xpRule.Stat),
                        Quantity = ActivityClassifier.Measured(run, xpRule.Measure),
                        Rate = xpRule.Rate,
                        Cap = xpRule.ActivityCap
                    };

                    earnings.Add((run.Id, earning));
                }
            }
        }

        return earnings.ToLookup(e => e.ActivityId, e => e.Earning);
    }

    private static bool IsBrick(StravaActivity ride, StravaActivity run)
    {
        var rideEnd = ride.StartDate.AddSeconds(ride.ElapsedTime);
        var gap = run.StartDate - rideEnd;

        return gap >= TimeSpan.Zero && gap <= MaxGap;
    }
}
