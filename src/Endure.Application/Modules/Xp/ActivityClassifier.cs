using Endure.Application.Modules.ContentPacks;
using Endure.Domain.Modules.Activities.Entities;
using Endure.Domain.Modules.Xp.Entities;

namespace Endure.Application.Modules.Xp;

internal static class ActivityClassifier
{
    private static readonly HashSet<string> EnduranceSportTypes =
    [
        "Run",
        "TrailRun",
        "VirtualRun",
        "Ride",
        "MountainBikeRide",
        "GravelRide",
        "VirtualRide",
        "Handcycle",
        "Velomobile",
        "Swim",
        "StairStepper"
    ];

    private static readonly HashSet<string> StrengthSportTypes =
    [
        "WeightTraining",
        "Crossfit"
    ];

    internal static ActivityClassification Classify(StravaActivity activity, XpConfig xpConfig, ContentPack contentPack, IReadOnlyDictionary<long, bool> recoveryOverrides)
    {
        var isRecovery = IsRecovery(activity, xpConfig, recoveryOverrides);
        var earnings = new List<StatEarning>();

        if (!isRecovery)
        {
            var movingMinutes = activity.MovingTime / 60m;

            if (EnduranceSportTypes.Contains(activity.SportType))
            {
                earnings.Add(new StatEarning { Stat = StatKey.End, Quantity = movingMinutes, Rate = contentPack.EndXpPerMinute, Cap = contentPack.EndActivityCap });
            }

            if (StrengthSportTypes.Contains(activity.SportType))
            {
                earnings.Add(new StatEarning { Stat = StatKey.Str, Quantity = movingMinutes, Rate = xpConfig.StrXpPerMinute, Cap = CoreStats.StrActivityCap });
            }

            foreach (var xpRule in contentPack.XpRules)
            {
                if (xpRule.Kind == XpRuleKind.PerActivity && xpRule.SportTypes.Contains(activity.SportType))
                {
                    earnings.Add(new StatEarning { Stat = new StatKey(xpRule.Stat), Quantity = Measured(activity, xpRule.Measure), Rate = xpRule.Rate, Cap = xpRule.ActivityCap });
                }
            }
        }

        var activityClassification = new ActivityClassification
        {
            IsRecovery = isRecovery,
            Earnings = earnings
        };

        return activityClassification;
    }

    internal static bool IsRecovery(StravaActivity activity, XpConfig xpConfig, IReadOnlyDictionary<long, bool> recoveryOverrides)
    {
        if (recoveryOverrides.TryGetValue(activity.Id, out var recoveryOverride))
        {
            return recoveryOverride;
        }

        return xpConfig.RecoveryKeywords
            .Any(k => activity.Name.Contains(k, StringComparison.OrdinalIgnoreCase));
    }

    internal static decimal Measured(StravaActivity activity, Measure measure)
    {
        switch (measure)
        {
            case Measure.MovingMinutes:
                return activity.MovingTime / 60m;
            case Measure.DistanceKm:
                return activity.Distance / 1000m;
            default:
                return activity.TotalElevationGain;
        }
    }
}
