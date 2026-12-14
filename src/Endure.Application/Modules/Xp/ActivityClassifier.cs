using Endure.Domain.Modules.Activities.Entities;
using Endure.Domain.Modules.Xp.Entities;

namespace Endure.Application.Modules.Xp;

internal static class ActivityClassifier
{
    private enum SportCategory
    {
        None,
        Running,
        Endurance,
        Strength
    }

    private static readonly Dictionary<string, SportCategory> SportCategories = new()
    {
        ["Run"] = SportCategory.Running,
        ["TrailRun"] = SportCategory.Running,
        ["VirtualRun"] = SportCategory.Running,

        ["Ride"] = SportCategory.Endurance,
        ["MountainBikeRide"] = SportCategory.Endurance,
        ["GravelRide"] = SportCategory.Endurance,
        ["VirtualRide"] = SportCategory.Endurance,
        ["Handcycle"] = SportCategory.Endurance,
        ["Velomobile"] = SportCategory.Endurance,
        ["Swim"] = SportCategory.Endurance,
        ["StairStepper"] = SportCategory.Endurance,

        ["WeightTraining"] = SportCategory.Strength,
        ["Crossfit"] = SportCategory.Strength,

        ["EBikeRide"] = SportCategory.None,
        ["EMountainBikeRide"] = SportCategory.None,
        ["Walk"] = SportCategory.None,
        ["Hike"] = SportCategory.None,
        ["Snowshoe"] = SportCategory.None,
        ["AlpineSki"] = SportCategory.None,
        ["BackcountrySki"] = SportCategory.None,
        ["NordicSki"] = SportCategory.None,
        ["RollerSki"] = SportCategory.None,
        ["Snowboard"] = SportCategory.None,
        ["IceSkate"] = SportCategory.None,
        ["InlineSkate"] = SportCategory.None,
        ["Skateboard"] = SportCategory.None,
        ["Rowing"] = SportCategory.None,
        ["VirtualRow"] = SportCategory.None,
        ["Canoeing"] = SportCategory.None,
        ["Kayaking"] = SportCategory.None,
        ["StandUpPaddling"] = SportCategory.None,
        ["Surfing"] = SportCategory.None,
        ["Kitesurf"] = SportCategory.None,
        ["Windsurf"] = SportCategory.None,
        ["Sail"] = SportCategory.None,
        ["Elliptical"] = SportCategory.None,
        ["HighIntensityIntervalTraining"] = SportCategory.None,
        ["Workout"] = SportCategory.None,
        ["Pilates"] = SportCategory.None,
        ["Yoga"] = SportCategory.None,
        ["RockClimbing"] = SportCategory.None,
        ["Golf"] = SportCategory.None,
        ["Wheelchair"] = SportCategory.None,
        ["Badminton"] = SportCategory.None,
        ["Basketball"] = SportCategory.None,
        ["Cricket"] = SportCategory.None,
        ["Dance"] = SportCategory.None,
        ["Padel"] = SportCategory.None,
        ["Pickleball"] = SportCategory.None,
        ["Racquetball"] = SportCategory.None,
        ["Soccer"] = SportCategory.None,
        ["Squash"] = SportCategory.None,
        ["TableTennis"] = SportCategory.None,
        ["Tennis"] = SportCategory.None,
        ["Volleyball"] = SportCategory.None
    };

    internal static ActivityClassification Classify(StravaActivity activity, XpConfig xpConfig, IReadOnlyDictionary<long, bool> recoveryOverrides)
    {
        var isRecovery = xpConfig.RecoveryKeywords
            .Any(k => activity.Name.Contains(k, StringComparison.OrdinalIgnoreCase));

        if (recoveryOverrides.TryGetValue(activity.Id, out var recoveryOverride))
        {
            isRecovery = recoveryOverride;
        }

        var sportCategory = SportCategories.GetValueOrDefault(activity.SportType, SportCategory.None);

        if (isRecovery)
        {
            sportCategory = SportCategory.None;
        }

        var activityClassification = new ActivityClassification
        {
            IsRecovery = isRecovery,
            FeedsEnd = sportCategory == SportCategory.Running || sportCategory == SportCategory.Endurance,
            FeedsVrt = sportCategory == SportCategory.Running,
            FeedsStr = sportCategory == SportCategory.Strength
        };

        return activityClassification;
    }
}
